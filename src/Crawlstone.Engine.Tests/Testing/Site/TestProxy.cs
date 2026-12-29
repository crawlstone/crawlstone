using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Crawlstone.Engine.Tests.Testing.Site;

// An HTTP forward proxy inside the test process that finds every name on the loopback address, where the site is
public sealed class TestProxy : IAsyncDisposable
{
    // Ways to leave a question open, beside a status that says nothing
    public const int Silence = 0;

    public const int HangUp = -1;

    private readonly string? _authorization;

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly CancellationTokenSource _stopping = new();

    private readonly ConcurrentQueue<string> _requests = new();

    private readonly ConcurrentQueue<string> _wire = new();

    private readonly ConcurrentQueue<string> _heard = new();

    private readonly SemaphoreSlim? _places;

    private long _said;

    private readonly Task _accepting;

    public TestProxy(string? user = null, string? password = null)
    {
        _authorization = user is null
            ? null
            : $"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}"))}";

        _listener.Start();
        _accepting = AcceptAsync();
    }

    // Set for a proxy that is spoken to over TLS
    public X509Certificate2? Certificate { get; init; }

    public Uri Address => new($"{(Certificate is null ? "http" : "https")}://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");

    // The first line of every request, refused ones included
    public IReadOnlyList<string> Requests => [.. _requests];

    // All that came in, as anybody on the way could read it
    public string Wire => string.Concat(_wire);

    // What its seller would count, both ways together
    public long Bytes => Wire.Length + Interlocked.Read(ref _said);

    // The same as the proxy itself reads it, tunnels included
    public string Heard => Certificate is null ? Wire : string.Concat(_heard);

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

    // Set to leave open what Crawlstone asks the proxy itself, which is a tunnel or a page nobody has
    public int? LeavesQuestionsWith { get; set; }

    // Set to answer them only once the patience of whoever asked ran out
    public bool AnswersLate { get; set; }

    // Set to answer the tunnels among them all the same
    public bool AnswersTunnels { get; set; }

    // Set to ask for the password without a word on how to give it
    public bool NamesNoScheme { get; set; }

    // Set to open tunnels with the number of the status alone, which clients have to take
    public bool NamesNoReason { get; set; }

    // Set to let further connections wait until one of them ends
    public int MostConnections
    {
        init => _places = new SemaphoreSlim(value);
    }

    // Where a site is that answers on port 443, which no test can take
    public int SecurePort { get; set; } = 443;

    // Called when a question is met with silence, for a test to let the time pass
    public Action? LetsPatienceRunOut { get; set; }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync(_stopping.Token);
                var isLast = TakesOneConnection;

                // Before the answer, or the next connection is taken and broken off instead of refused
                if (isLast) _listener.Stop();

                _ = ServeAsync(client);
                if (isLast) return;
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
            if (_places is not null) await _places.WaitAsync(_stopping.Token);
            await using var stream = await OpenAsync(client.GetStream());
            await ServeAsync(stream);
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException
            or AuthenticationException)
        {
            // Either side hung up
        }
        finally
        {
            _places?.Release();
        }
    }

    private async Task<Stream> OpenAsync(Stream connection)
    {
        var wire = new WireTap(connection, _wire.Enqueue, count => Interlocked.Add(ref _said, count));
        if (Certificate is null) return wire;

        var secure = new SslStream(wire);
        await secure.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = Certificate });

        return new WireTap(secure, _heard.Enqueue);
    }

    private async Task ServeAsync(Stream stream)
    {
        do
        {
            var head = await ReadHeadAsync(stream);
            _requests.Enqueue(head[0]);
            if (HangsUp || (HangsUpOn is not null && head[0].Contains(HangsUpOn))) return;

            if (AnswersLate && IsQuestion(head[0])) LetsPatienceRunOut?.Invoke();

            if (LeavesQuestionsWith is { } way && IsQuestion(head[0]))
            {
                await LeaveOpenAsync(stream, way);
                return;
            }

            await AnswerAsync(stream, head);
        }
        while (KeepsConnections);
    }

    private bool IsQuestion(string line) =>
        line.Contains("//nobody.invalid/")
        || (!AnswersTunnels && line.StartsWith("CONNECT ", StringComparison.Ordinal));

    private async Task LeaveOpenAsync(Stream stream, int way)
    {
        if (way is HangUp) return;

        if (way is not Silence)
        {
            await WriteAsync(stream, RefusalWith(way));
            return;
        }

        LetsPatienceRunOut?.Invoke();
        await stream.CopyToAsync(Stream.Null, _stopping.Token);
    }

    private async Task AnswerAsync(Stream stream, string[] head)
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
        $"HTTP/1.1 {status} Refused\r\n{(NamesNoScheme ? "" : "Proxy-Authenticate: Basic realm=\"proxy\"\r\n")}"
        + $"Content-Length: 0\r\nConnection: {(KeepsConnections ? "keep-alive" : "close")}\r\n\r\n";

    private async Task ForwardAsync(Stream client, string[] head)
    {
        var line = head[0].Split(' ');
        var isTunnel = line[0] == "CONNECT";
        var target = new Uri(isTunnel ? $"http://{line[1]}" : line[1]);

        using var site = new TcpClient();
        await site.ConnectAsync(IPAddress.Loopback, PortOf(target), _stopping.Token);
        var server = site.GetStream();

        if (isTunnel)
            await WriteAsync(client, $"HTTP/1.1 200{(NamesNoReason ? "" : " Connection established")}\r\n\r\n");
        else
            await WriteAsync(server, RequestFor(target, line, head));

        await Task.WhenAny(
            client.CopyToAsync(server, _stopping.Token),
            server.CopyToAsync(client, _stopping.Token));
    }

    private int PortOf(Uri target) =>
        target.Port is 443
            ? SecurePort
            : target.Port;

    // One request and its answer; the site closes its side, so the end shows, and the client's stays open
    private async Task RelayAsync(Stream client, string[] head)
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

    private async Task<string[]> ReadHeadAsync(Stream stream)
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

    private async Task WriteAsync(Stream stream, string text) =>
        await stream.WriteAsync(Encoding.ASCII.GetBytes(text), _stopping.Token);

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _accepting;
        _listener.Stop();
        _stopping.Dispose();
    }
}
