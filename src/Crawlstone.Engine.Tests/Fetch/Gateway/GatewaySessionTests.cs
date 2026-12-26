using System.Net;
using System.Net.Sockets;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Fetch.Gateway;

public class GatewaySessionTests : GatewayTestBase
{
    private const int MostConnections = 64;

    private readonly FakeTimeProvider _time = new();

    internal override NetworkClock Clock => new(_time);

    [Fact]
    public async Task Given_A_Password_Of_No_Session_Nothing_Is_Passed_On()
    {
        // Arrange
        var host = Site.NewHost();

        // Act
        var answer = await ClientOf(Gateway, Pages.Secret).GetAsync(host.Url("/"), Ct);

        // Assert
        host.Requests.Should().BeEmpty();
        answer.StatusCode.Should().Be(HttpStatusCode.ProxyAuthenticationRequired);
    }

    [Fact]
    public async Task Given_No_Password_Nothing_Is_Passed_On()
    {
        // Arrange
        var host = Site.NewHost();
        using var session = Gateway.Open(Egress.Direct);

        // Act
        var stream = await SendRawAsync($"POST {host.Url("/")} HTTP/1.1\r\nContent-Length: 4\r\n\r\nbody");
        var answer = await ReadToEndAsync(stream);

        // Assert
        host.Requests.Should().BeEmpty();
        answer.Should().StartWith("HTTP/1.1 407 ");
    }

    [Fact]
    public async Task Given_An_Ended_Session_Its_Password_Opens_Nothing()
    {
        // Arrange
        var host = Site.NewHost();
        var session = Gateway.Open(Egress.Direct);
        session.Dispose();

        // Act
        var answer = await ClientOf(session).GetAsync(host.Url("/"), Ct);

        // Assert
        Gateway.Sessions.Should().Be(0);
        host.Requests.Should().BeEmpty();
        answer.StatusCode.Should().Be(HttpStatusCode.ProxyAuthenticationRequired);
    }

    [Fact]
    public async Task Given_An_Open_Tunnel_The_End_Of_Its_Session_Closes_It()
    {
        // Arrange
        var session = Gateway.Open(Egress.Direct);
        var tunnel = await TunnelAsync(session.Authorization);

        // Act
        session.Dispose();

        // Assert
        await ReadToEndAsync(tunnel);
    }

    [Fact]
    public async Task Given_An_Open_Tunnel_The_End_Of_The_Gateway_Closes_It()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var tunnel = await TunnelAsync(session.Authorization);

        // Act
        await Gateway.StopAsync(Ct);

        // Assert
        await ReadToEndAsync(tunnel);
    }

    [Fact]
    public async Task Given_A_Tunnel_Where_Nothing_Moves_It_Is_Closed_After_A_Minute()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var tunnel = await TunnelAsync(session.Authorization);

        // Act
        _time.Advance(TimeSpan.FromSeconds(59));
        var before = session.Connections;
        _time.Advance(TimeSpan.FromSeconds(1));

        // Assert
        before.Should().Be(1);
        await ReadToEndAsync(tunnel);
    }

    [Fact]
    public async Task Given_A_Connection_That_Never_Says_Who_It_Is_It_Is_Closed_After_Ten_Seconds()
    {
        // Arrange
        var silent = await SendRawAsync("GET http://shop.test/ HTTP/1.1\r\n\r\n");
        await silent.ReadExactlyAsync(new byte[12], Ct);

        // Act
        _time.Advance(TimeSpan.FromSeconds(10));

        // Assert
        await ReadToEndAsync(silent);
    }

    [Fact]
    public async Task Given_Too_Many_Connections_The_Next_One_Is_Refused_Until_One_Ends()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var tunnels = new List<NetworkStream>();

        for (var number = 0; number < MostConnections; number++)
        {
            tunnels.Add(await TunnelAsync(session.Authorization));
        }

        // Act
        var refused = await ReadToEndAsync(await SendRawAsync(ConnectWith(session.Authorization)));

        // Assert
        refused.Should().StartWith("HTTP/1.1 503 ");
        session.Connections.Should().Be(MostConnections);
    }

    [Fact]
    public async Task Given_An_Endless_Download_The_Session_Ends_At_Its_Limit()
    {
        // Arrange
        var left = new TaskCompletionSource();
        var buffer = new byte[1024 * 1024];
        using var session = Gateway.Open(Egress.Direct);
        var host = Site.NewHost().Answer("/", SiteAnswers.Endless(left));
        await using var body = await ClientOf(session).GetStreamAsync(host.Url("/"), Ct);
        var read = async () =>
        {
            while (await body.ReadAsync(buffer, Ct) > 0)
            {
            }
        };

        // Act
        await read.Should().ThrowAsync<IOException>();
        await left.Task.WaitAsync(Ct);

        // Assert
        session.HasUsedUp.Should().BeTrue();
        session.TryEnter().Should().BeNull();
    }

    private async Task<NetworkStream> TunnelAsync(string authorization)
    {
        var stream = await SendRawAsync(ConnectWith(authorization));
        await stream.ReadExactlyAsync(new byte["HTTP/1.1 200 Connected\r\n\r\n".Length], Ct);

        return stream;
    }

    private string ConnectWith(string authorization) =>
        $"CONNECT {Site.Host(SiteHosts.Shop).Url("/").Authority} HTTP/1.1\r\nProxy-Authorization: {authorization}\r\n\r\n";
}
