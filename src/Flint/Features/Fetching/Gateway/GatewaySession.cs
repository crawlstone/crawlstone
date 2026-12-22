using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Flint.Features.Fetching.Http;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Gateway;

/// <summary>
/// What one browser context may do through the gateway. Its password opens the gateway until it is disposed, which
/// also closes every connection it still has.
/// </summary>
internal sealed class GatewaySession : IDisposable
{
    public const string User = "flint";

    // More than Chrome opens to a proxy, web sockets aside
    private const int MostConnections = 64;

    public const long MostBytes = 200L * 1024 * 1024;

    // Never disposed: a connection that just starts still asks for its token
    private readonly CancellationTokenSource _ending = new();

    // The last failure per host and port; one that worked since has none
    private readonly ConcurrentDictionary<string, FlintException> _failures = new();

    private readonly Action<GatewaySession> _onDisposed;

    private volatile bool _hasConnected;

    private int _connections;

    private long _bytes;

    public GatewaySession(Egress egress, Action<GatewaySession> onDisposed)
    {
        Egress = egress;
        _onDisposed = onDisposed;
        Password = RandomNumberGenerator.GetHexString(64, lowercase: true);

        var pair = Encoding.ASCII.GetBytes($"{User}:{Password}");
        Authorization = $"Basic {Convert.ToBase64String(pair)}";
    }

    public Egress Egress { get; }

    public string Password { get; }

    // The header a request of this session carries
    public string Authorization { get; }

    public CancellationToken Ended => _ending.Token;

    public int Connections => Volatile.Read(ref _connections);

    public bool HasUsedUp => Interlocked.Read(ref _bytes) > MostBytes;

    /// <summary>Counts a connection in, and out again when disposed; null when there are too many.</summary>
    public IDisposable? TryEnter()
    {
        if (HasUsedUp) return null;
        if (Interlocked.Increment(ref _connections) <= MostConnections) return new Place(this);

        Interlocked.Decrement(ref _connections);
        return null;
    }

    /// <summary>Ends the session's connections once it moved more than a page may.</summary>
    public void Count(int bytes)
    {
        if (Interlocked.Add(ref _bytes, bytes) > MostBytes) _ending.Cancel();
    }

    public void Record(Uri target, FlintException? failure)
    {
        if (failure is null)
        {
            _hasConnected = true;
            _failures.TryRemove(target.Authority, out _);
            return;
        }

        // A page can open as many connections as a proxy takes, so one refused after others is no fault of the proxy
        _failures[target.Authority] = _hasConnected && NetworkFailures.IsOfProxy(failure)
            ? HttpTunnel.Refused("The proxy opened no further connection for the page", failure)
            : failure;
    }

    /// <summary>Why the last connection to the URL's host did not come about, or null.</summary>
    public FlintException? FailureAt(Uri url) => _failures.GetValueOrDefault(AuthorityOf(url));

    // As the gateway sees it, which knows no https
    private static string AuthorityOf(Uri url) =>
        new UriBuilder(Uri.UriSchemeHttp, url.IdnHost, url.Port).Uri.Authority;

    public void Dispose()
    {
        _onDisposed(this);
        _ending.Cancel();
    }

    private sealed class Place(GatewaySession session) : IDisposable
    {
        public void Dispose() => Interlocked.Decrement(ref session._connections);
    }
}
