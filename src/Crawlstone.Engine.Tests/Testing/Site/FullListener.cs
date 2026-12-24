using System.Net;
using System.Net.Sockets;

namespace Crawlstone.Engine.Tests.Testing.Site;

// A port that leaves every new connection waiting, as an address behind a silent firewall does
public sealed class FullListener : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    private readonly List<Socket> _queue = [];

    public FullListener()
    {
        _listener.Start(1);

        // More than the system lets wait at an address that never accepts one
        for (var number = 0; number < 8; number++)
        {
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            _ = socket.ConnectAsync(_listener.LocalEndpoint);
            _queue.Add(socket);
        }
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public void Dispose()
    {
        _queue.ForEach(socket => socket.Dispose());
        _listener.Dispose();
    }
}
