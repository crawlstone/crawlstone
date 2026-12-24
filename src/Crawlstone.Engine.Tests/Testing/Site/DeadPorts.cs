using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace Crawlstone.Engine.Tests.Testing.Site;

// Ports of the loopback address nobody listens on, and nobody can: each stays bound until the run ends. A free one goes
// to the next connection of any test, and then it answers.
public static class DeadPorts
{
    private static readonly ConcurrentBag<Socket> Held = [];

    public static int Next()
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        Held.Add(socket);

        return ((IPEndPoint)socket.LocalEndPoint!).Port;
    }
}
