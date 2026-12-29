using System.Net;
using System.Net.Sockets;

namespace Crawlstone.Engine.Tests.Fetch.Http.Support;

// An HTTP proxy that is taken for a SOCKS5 one, whose greeting is no request to it
internal sealed class HttpOnlyProxy : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly CancellationTokenSource _stopping = new();

    private readonly Task _serving;

    public HttpOnlyProxy()
    {
        _listener.Start();
        _serving = ServeAsync();
    }

    public Uri Address => new($"socks5://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}");

    private async Task ServeAsync()
    {
        try
        {
            using var client = await _listener.AcceptTcpClientAsync(_stopping.Token);
            var stream = client.GetStream();
            await stream.ReadExactlyAsync(new byte[3], _stopping.Token);
            await stream.WriteAsync("HTTP/1.1 400 Bad Request\r\n\r\n"u8.ToArray(), _stopping.Token);
        }
        catch (OperationCanceledException)
        {
            // Nobody came
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        await _serving;
        _listener.Dispose();
        _stopping.Dispose();
    }
}
