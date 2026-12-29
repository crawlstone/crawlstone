using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Crawlstone.Engine.Tests.Fetch.Support;

// A site that answers each request with these very bytes, which no proper server would send
public sealed class RawSite : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly byte[] _answer;

    public RawSite(string answer)
    {
        _answer = Encoding.Latin1.GetBytes(answer);
        _listener.Start();
        _ = ServeAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                using var client = await _listener.AcceptTcpClientAsync();
                var stream = client.GetStream();
                var buffer = new byte[8 * 1024];

                await stream.ReadAtLeastAsync(buffer, 1, throwOnEndOfStream: false);
                await stream.WriteAsync(_answer);
                client.Client.Shutdown(SocketShutdown.Send);

                // Until the reader has it all and hangs up, or the close could take the answer with it
                await stream.CopyToAsync(Stream.Null);
            }
        }
        catch (Exception exception) when (exception is SocketException or IOException or ObjectDisposedException)
        {
            // The test is over
        }
    }

    public void Dispose() => _listener.Dispose();
}
