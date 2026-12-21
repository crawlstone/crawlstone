using System.Net;
using System.Net.Sockets;

namespace Flint.Tests.Testing.Site;

// Ports of the loopback address nobody listens on
public static class DeadPorts
{
    public static int Next()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
