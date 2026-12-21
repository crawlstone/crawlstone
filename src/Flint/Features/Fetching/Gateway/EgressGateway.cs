using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Flint.Features.Fetching.Http;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.Fetching.Gateway;

/// <summary>
/// The proxy on the loopback address that is Chrome's only way out, so every connection of a page is dialed as Flint
/// dials its own (docs/plan/20-fetch-engine.md §4.3).
/// </summary>
internal sealed partial class EgressGateway(
    EgressNetwork network, NetworkClock clock, IOptionsMonitor<FetchingOptions> options, ILogger<EgressGateway> logger)
    : IHostedService, IDisposable
{
    // Until a connection can be accepted again, such as after the process ran out of handles
    private static readonly TimeSpan AcceptPause = TimeSpan.FromMilliseconds(100);

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly CancellationTokenSource _stopping = new();

    private readonly ConcurrentDictionary<string, GatewaySession> _sessions = new();

    private Task _accepting = Task.CompletedTask;

    public NetworkClock Clock => clock;

    public int Port { get; private set; }

    public string Address => $"{Uri.UriSchemeHttp}://{IPAddress.Loopback}:{Port}";

    public int Sessions => _sessions.Count;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _accepting = AcceptAsync();

        return Task.CompletedTask;
    }

    /// <summary>Lets whoever has the session's password out through its egress, until it is disposed.</summary>
    public GatewaySession Open(Egress egress)
    {
        var session = new GatewaySession(egress, Close);
        _sessions[session.Authorization] = session;

        return session;
    }

    public GatewaySession? SessionOf(string? authorization) =>
        authorization is null
            ? null
            : _sessions.GetValueOrDefault(authorization);

    /// <summary>Connects to a site for a session, or throws the `FlintException` that says why not.</summary>
    public async Task<Stream> DialAsync(Uri target, Egress egress, CancellationToken cancellationToken)
    {
        // Whatever the name: a page that reaches the gateway through itself would do so again and again
        if (target.Port == Port) throw new FlintException(new FlintError(
            ErrorCode.BlockedAddress, $"Flint doesn't connect to port {Port} of {target.IdnHost}"));

        var limit = TimeSpan.FromSeconds(options.CurrentValue.ConnectTimeoutSeconds);
        using var timeout = new CancellationTokenSource(limit, clock.Provider);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);

        try
        {
            var site = new DnsEndPoint(target.IdnHost, target.Port);
            return await network.DialAsync(site, egress, either.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw NetworkFailures.TranslateDial(new TimeoutException(exception.Message, exception), target);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw NetworkFailures.TranslateDial(exception, target);
        }
    }

    private void Close(GatewaySession session) => _sessions.TryRemove(session.Authorization, out _);

    private async Task AcceptAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(_stopping.Token);
                _ = ServeAsync(client);
            }
            catch (SocketException exception)
            {
                LogNotAccepted(exception.SocketErrorCode);
                await Task.Delay(AcceptPause, clock.Provider, CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using var _ = client;
        client.NoDelay = true;

        try
        {
            var connection = new GatewayConnection(this, client.GetStream());
            await connection.ServeAsync(_stopping.Token);
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException)
        {
            // Either side hung up, or the session ended
        }
        catch (Exception exception)
        {
            LogFailed(exception);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();
        await _accepting;
        _listener.Stop();
    }

    public void Dispose()
    {
        _stopping.Cancel();
        _listener.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The egress gateway could not accept a connection: {Error}")]
    private partial void LogNotAccepted(SocketError error);

    [LoggerMessage(Level = LogLevel.Error, Message = "A connection through the egress gateway failed")]
    private partial void LogFailed(Exception exception);
}
