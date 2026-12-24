using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// A site that takes whole requests with the body `x` and hangs up on each, by a reset or by a close
public sealed class BreakingSite : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly bool _resets;

    private int _requests;

    public BreakingSite(bool resets)
    {
        _resets = resets;
        _listener.Start();
        _ = ServeAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public int Requests => Volatile.Read(ref _requests);

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                using var client = await _listener.AcceptTcpClientAsync();
                await ReadRequestAsync(client.GetStream());
                Interlocked.Increment(ref _requests);

                // Disposing alone says goodbye first
                if (_resets) client.Client.Close(0);
            }
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            // The test is over
        }
    }

    // Whatever stayed unread would turn the close into a reset
    private static async Task ReadRequestAsync(NetworkStream stream)
    {
        var request = new StringBuilder();
        var buffer = new byte[1024];

        while (!request.ToString().EndsWith("\r\n\r\nx", StringComparison.Ordinal))
        {
            var count = await stream.ReadAsync(buffer);
            if (count == 0) return;

            request.Append(Encoding.Latin1.GetString(buffer, 0, count));
        }
    }

    public void Dispose() => _listener.Dispose();
}
