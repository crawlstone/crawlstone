using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Crawlstone.Engine.Tests.Testing.Site;

// A SOCKS5 proxy inside the test process that finds every name on the loopback address, where the site is
public sealed class TestSocksProxy : IAsyncDisposable
{
    private const byte Version = 5;

    private const byte NoPassword = 0;

    private const byte ByPassword = 2;

    private const byte NoneOfThese = 255;

    private readonly string? _login;

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly CancellationTokenSource _stopping = new();

    private readonly ConcurrentQueue<string> _targets = new();

    private readonly ConcurrentQueue<string> _heard = new();

    private readonly Task _accepting;

    public TestSocksProxy(string? user = null, string? password = null)
    {
        _login = user is null ? null : $"{user}:{password}";
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public Uri Address => new($"socks5://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");

    // host:port of every connection it was asked for
    public IReadOnlyList<string> Targets => [.. _targets];

    // All that came through its tunnels towards a site
    public string Heard => string.Concat(_heard);

    // Set to refuse every connection with this answer
    public byte Answer { get; set; }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync(_stopping.Token);
                _ = ServeAsync(client);
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or SocketException)
        {
            // The proxy stops
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using var _ = client;

        try
        {
            var stream = client.GetStream();
            if (await AuthenticateAsync(stream)) await ForwardAsync(stream);
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException)
        {
            // Either side hung up
        }
    }

    private async Task<bool> AuthenticateAsync(NetworkStream client)
    {
        var greeting = await ReadAsync(client, 2);
        var methods = await ReadAsync(client, greeting[1]);
        var method = _login is null ? NoPassword : ByPassword;
        var isOffered = methods.Contains(method);

        await client.WriteAsync(new[] { Version, isOffered ? method : NoneOfThese }, _stopping.Token);
        if (!isOffered || method == NoPassword) return isOffered;

        await ReadAsync(client, 1);
        var user = await ReadTextAsync(client);
        var password = await ReadTextAsync(client);
        var isKnown = $"{user}:{password}" == _login;
        await client.WriteAsync(isKnown ? "\u0001\0"u8.ToArray() : "\u0001\u0001"u8.ToArray(), _stopping.Token);

        return isKnown;
    }

    private async Task ForwardAsync(NetworkStream client)
    {
        var request = await ReadAsync(client, 4);
        var host = request[3] == 3
            ? await ReadTextAsync(client)
            : new IPAddress(await ReadAsync(client, request[3] == 1 ? 4 : 16)).ToString();

        var port = await ReadAsync(client, 2);
        var number = (port[0] << 8) | port[1];
        _targets.Enqueue($"{host}:{number}");

        byte[] answer = [Version, Answer, 0, 1, 127, 0, 0, 1, 0, 0];
        await client.WriteAsync(answer, _stopping.Token);
        if (Answer != 0) return;

        using var site = new TcpClient();
        await site.ConnectAsync(IPAddress.Loopback, number, _stopping.Token);
        var server = site.GetStream();
        var tapped = new WireTap(client, _heard.Enqueue);

        await Task.WhenAny(
            tapped.CopyToAsync(server, _stopping.Token),
            server.CopyToAsync(client, _stopping.Token));
    }

    private async Task<string> ReadTextAsync(NetworkStream client)
    {
        var length = await ReadAsync(client, 1);

        return Encoding.UTF8.GetString(await ReadAsync(client, length[0]));
    }

    private async Task<byte[]> ReadAsync(NetworkStream client, int length)
    {
        var bytes = new byte[length];
        await client.ReadExactlyAsync(bytes, _stopping.Token);

        return bytes;
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _accepting;
        _listener.Stop();
        _stopping.Dispose();
    }
}
