using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Flint.Tests.Testing.Site;

// An HTTP forward proxy inside the test process that finds every name on the loopback address, where the site is
public sealed class TestProxy : IAsyncDisposable
{
    private readonly string? _authorization;

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly CancellationTokenSource _stopping = new();

    private readonly ConcurrentQueue<string> _requests = new();

    private readonly Task _accepting;

    public TestProxy(string? user = null, string? password = null)
    {
        _authorization = user is null
            ? null
            : $"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}"))}";

        _listener.Start();
        _accepting = AcceptAsync();
    }

    public Uri Address => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");

    // The first line of every request, refused ones included
    public IReadOnlyList<string> Requests => [.. _requests];

    // Unset to let everybody through until it is set again, whatever the password
    public bool Asks { get; set; } = true;

    // Set to hand every header to the site, the ones meant for the proxy included
    public bool PassesOnEveryHeader { get; set; }

    // Set to read each request of a connection as a proxy should, not only the first, and to keep it after a 407
    public bool KeepsConnections { get; set; }

    // Set to answer every request with it, as a proxy does that refuses a host
    public int? RefuseWith { get; set; }

    // Set to turn down tunnels to all ports but 443 with it before the password counts, as Squid does by default
    public int? ForbidTunnelsWith { get; set; }

    // Set to close every connection once it read the request
    public bool HangsUp { get; set; }

    // Set to do so for this host alone, as some proxies do for a site that is down
    public string? HangsUpOn { get; set; }

    // Set to close every connection as soon as it is there
    public bool ClosesAtOnce { get; set; }

    // Set to refuse every connection after the first, as a proxy does whose customer pays for one at a time
    public bool TakesOneConnection { get; set; }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync(_stopping.Token);
                _ = ServeAsync(client);
                if (!TakesOneConnection) continue;

                _listener.Stop();
                return;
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
        if (ClosesAtOnce) return;

        try
        {
            var stream = client.GetStream();

            do
            {
                var head = await ReadHeadAsync(stream);
                _requests.Enqueue(head[0]);
                if (HangsUp || (HangsUpOn is not null && head[0].Contains(HangsUpOn))) return;

                await AnswerAsync(stream, head);
            }
            while (KeepsConnections);
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException)
        {
            // Either side hung up
        }
    }

    private async Task AnswerAsync(NetworkStream stream, string[] head)
    {
        if (StatusFor(head) is { } refusal)
            await WriteAsync(stream, RefusalWith(refusal));
        else if (KeepsConnections && !head[0].StartsWith("CONNECT ", StringComparison.Ordinal))
            await RelayAsync(stream, head);
        else
            await ForwardAsync(stream, head);
    }

    private int? StatusFor(string[] head)
    {
        var isForbidden = head[0].StartsWith("CONNECT ", StringComparison.Ordinal) && !head[0].Contains(":443 ");
        if (ForbidTunnelsWith is not null && isForbidden) return ForbidTunnelsWith;
        if (_authorization is not null && Asks && !head.Contains($"Proxy-Authorization: {_authorization}")) return 407;

        return RefuseWith;
    }

    private string RefusalWith(int status) =>
        $"HTTP/1.1 {status} Refused\r\nProxy-Authenticate: Basic realm=\"proxy\"\r\n"
        + $"Content-Length: 0\r\nConnection: {(KeepsConnections ? "keep-alive" : "close")}\r\n\r\n";

    private async Task ForwardAsync(NetworkStream client, string[] head)
    {
        var line = head[0].Split(' ');
        var isTunnel = line[0] == "CONNECT";
        var target = new Uri(isTunnel ? $"http://{line[1]}" : line[1]);

        using var site = new TcpClient();
        await site.ConnectAsync(IPAddress.Loopback, target.Port, _stopping.Token);
        var server = site.GetStream();

        if (isTunnel)
            await WriteAsync(client, "HTTP/1.1 200 Connection established\r\n\r\n");
        else
            await WriteAsync(server, RequestFor(target, line, head));

        await Task.WhenAny(
            client.CopyToAsync(server, _stopping.Token),
            server.CopyToAsync(client, _stopping.Token));
    }

    // One request and its answer; the site closes its side, so the end shows, and the client's stays open
    private async Task RelayAsync(NetworkStream client, string[] head)
    {
        var line = head[0].Split(' ');
        var target = new Uri(line[1]);

        using var site = new TcpClient();
        await site.ConnectAsync(IPAddress.Loopback, target.Port, _stopping.Token);
        var server = site.GetStream();
        await WriteAsync(server, RequestFor(target, line, [.. head.Where(IsNotOfConnection), "Connection: close"]));

        using var reader = new StreamReader(server, Encoding.Latin1);
        var answer = await reader.ReadToEndAsync(_stopping.Token);
        await client.WriteAsync(
            Encoding.Latin1.GetBytes(answer.Replace("Connection: close\r\n", "", StringComparison.Ordinal)),
            _stopping.Token);
    }

    private static bool IsNotOfConnection(string header) =>
        !header.StartsWith("Connection:", StringComparison.OrdinalIgnoreCase);

    // The absolute form becomes the path, and what was meant for the proxy stays here
    private string RequestFor(Uri target, string[] line, string[] head)
    {
        var headers = head
            .Skip(1)
            .Where(header => PassesOnEveryHeader || !header.StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase));

        return $"{line[0]} {target.PathAndQuery} {line[2]}\r\n{string.Join("\r\n", headers)}\r\n\r\n";
    }

    private async Task<string[]> ReadHeadAsync(NetworkStream stream)
    {
        var next = new byte[1];
        var head = new StringBuilder();

        while (!head.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (await stream.ReadAsync(next, _stopping.Token) == 0) throw new IOException("Closed before a request");

            head.Append((char)next[0]);
        }

        return head.ToString().Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    }

    private async Task WriteAsync(NetworkStream stream, string text) =>
        await stream.WriteAsync(Encoding.ASCII.GetBytes(text), _stopping.Token);

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _accepting;
        _listener.Stop();
        _stopping.Dispose();
    }
}
