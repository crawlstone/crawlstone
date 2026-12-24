using System.Net;
using System.Net.Sockets;
using System.Text;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Gateway;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// The gateway on its own port, asked by plain clients in Chrome's place
public abstract class GatewayTestBase : NetworkTestBase
{
    private readonly List<IDisposable> _clients = [];

    internal EgressGateway Gateway { get; private set; } = null!;

    internal virtual NetworkClock Clock { get; } = new(TimeProvider.System);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Gateway = await StartAsync(null);
    }

    internal async Task<EgressGateway> StartAsync(Uri? systemProxy)
    {
        var network = NetworkBehind(systemProxy, Clock);
        var gateway = new EgressGateway(network, Clock, NullLogger<EgressGateway>.Instance);

        await gateway.StartAsync(Ct);
        _clients.Add(gateway);

        return gateway;
    }

    // Sends the password as Chrome does, after a 407
    internal HttpClient ClientOf(GatewaySession session, EgressGateway? gateway = null) =>
        ClientOf(gateway ?? Gateway, session.Password);

    internal HttpClient ClientOf(EgressGateway gateway, string password)
    {
        var handler = new SocketsHttpHandler
        {
            Proxy = ProxyOf(gateway, password)
        };

        handler.SslOptions.RemoteCertificateValidationCallback = (_, _, _, _) => true;
        var client = new HttpClient(handler);
        _clients.Add(client);

        return client;
    }

    internal static WebProxy ProxyOf(EgressGateway gateway, string password) =>
        new(gateway.Address)
        {
            Credentials = new NetworkCredential(GatewaySession.User, password)
        };

    // The bytes a client of the session sends first, and a stream to go on with
    internal async Task<NetworkStream> SendRawAsync(string text)
    {
        var client = new TcpClient();
        _clients.Add(client);
        await client.ConnectAsync(IPAddress.Loopback, Gateway.Port, Ct);

        var stream = client.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes(text), Ct);

        return stream;
    }

    // Until the gateway hangs up
    protected static async Task<string> ReadToEndAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.Latin1, leaveOpen: true);

        return await reader.ReadToEndAsync(Ct);
    }

    public override async ValueTask DisposeAsync()
    {
        _clients.ForEach(client => client.Dispose());
        await base.DisposeAsync();
    }
}
