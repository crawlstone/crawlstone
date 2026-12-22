using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Flint.Tests.Features.Fetching.Http.Support;

// Asks for the password only once a tunnel is tried, which then never opens; each wait is ended by the clock
internal sealed class LateAskingProxy : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly CancellationTokenSource _stopping = new();

    private readonly TaskCompletionSource _tunnelTried = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly Action _letsPatienceRunOut;

    private readonly Task _accepting;

    public LateAskingProxy(Action letsPatienceRunOut)
    {
        _letsPatienceRunOut = letsPatienceRunOut;
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public Uri Address => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");

    private async Task AcceptAsync()
    {
        var served = new List<Task>();

        try
        {
            while (true) served.Add(ServeAsync(await _listener.AcceptTcpClientAsync(_stopping.Token)));
        }
        catch (OperationCanceledException)
        {
            await Task.WhenAll(served);
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using var _ = client;

        try
        {
            var stream = client.GetStream();
            var head = await ReadHeadAsync(stream);

            if (head.StartsWith("CONNECT ", StringComparison.Ordinal))
            {
                _tunnelTried.TrySetResult();
                await stream.CopyToAsync(Stream.Null, _stopping.Token);
            }
            else if (head.Contains("//nobody.invalid/", StringComparison.Ordinal))
            {
                _letsPatienceRunOut();
                await _tunnelTried.Task.WaitAsync(_stopping.Token);
                await WriteAsync(stream, "407 Refused\r\nProxy-Authenticate: Basic realm=\"proxy\"");

                // Closed by the other side once it has read the answer
                await stream.CopyToAsync(Stream.Null, _stopping.Token);
                _letsPatienceRunOut();
            }
            else
            {
                var isLoggedIn = head.Contains("Proxy-Authorization:", StringComparison.Ordinal);
                await WriteAsync(stream, isLoggedIn
                    ? "200 OK\r\nContent-Type: text/html"
                    : "407 Refused\r\nProxy-Authenticate: Basic realm=\"proxy\"");
            }
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException)
        {
            // Either side hung up
        }
    }

    private async Task<string> ReadHeadAsync(NetworkStream stream)
    {
        var next = new byte[1];
        var head = new StringBuilder();

        while (!head.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (await stream.ReadAsync(next, _stopping.Token) == 0) throw new IOException("Closed before a request");

            head.Append((char)next[0]);
        }

        return head.ToString();
    }

    private async Task WriteAsync(NetworkStream stream, string answer) =>
        await stream.WriteAsync(
            Encoding.ASCII.GetBytes($"HTTP/1.1 {answer}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"),
            _stopping.Token);

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _accepting;
        _listener.Stop();
        _stopping.Dispose();
    }
}
