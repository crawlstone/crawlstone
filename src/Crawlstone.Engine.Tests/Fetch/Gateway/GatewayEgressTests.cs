using System.Net;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Gateway;

// Both kinds of proxy a session can leave through, which Chrome itself could not log in to
public class GatewayEgressTests : GatewayTestBase
{
    private const string User = "customer";

    public static TheoryData<string> Refused => RefusedHosts.All;

    [Fact]
    public async Task Given_An_Http_Proxy_With_A_Password_Both_Schemes_Go_Through_It()
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        using var session = Gateway.Open(Through(proxy.Address, Pages.Secret));

        // Act
        await ClientOf(session).GetStringAsync(host.Url("/"), Ct);
        await ClientOf(session).GetStringAsync(host.SecureUrl("/"), Ct);

        // Assert
        host.Paths.Should().Equal("/", "/");
        proxy.Requests.Should().Equal(
            $"CONNECT {host.Url("/").Authority} HTTP/1.1",
            $"CONNECT {host.SecureUrl("/").Authority} HTTP/1.1");
    }

    [Fact]
    public async Task Given_An_IPv6_Address_The_Proxy_Hears_It_In_Brackets()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            RefuseWith = 403
        };

        using var session = Gateway.Open(Through(proxy.Address, null));
        var url = new Uri($"http://[2606:2800:220:1::1]:{Site.Port}/");

        // Act
        await ClientOf(session).GetAsync(url, Ct);

        // Assert
        proxy.Requests.Should().Equal($"CONNECT {url.Authority} HTTP/1.1");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Socks_Proxy_Both_Schemes_Go_Through_It(bool hasPassword)
    {
        // Arrange
        await using var proxy = hasPassword ? new TestSocksProxy(User, Pages.Secret) : new TestSocksProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        using var session = Gateway.Open(Through(proxy.Address, hasPassword ? Pages.Secret : null));

        // Act
        await ClientOf(session).GetStringAsync(host.Url("/"), Ct);
        await ClientOf(session).GetStringAsync(host.SecureUrl("/"), Ct);

        // Assert
        host.Paths.Should().Equal("/", "/");
        proxy.Targets.Should().Equal(host.Url("/").Authority, host.SecureUrl("/").Authority);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Session_Behind_A_Proxy_Its_Traffic_Is_Counted_Both_Ways(bool isSecure)
    {
        // Arrange
        const int size = 100_000;
        await using var proxy = new TestProxy();
        var traffic = new ProxyTraffic();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(new string('x', size)));
        using var session = Gateway.Open(Through(proxy.Address, null), traffic);
        using var direct = Gateway.Open(Egress.Direct);
        var url = isSecure ? host.SecureUrl("/") : host.Url("/");

        // Act
        await ClientOf(session).GetStringAsync(url, Ct);
        await ClientOf(direct).GetStringAsync(url, Ct);

        // Assert
        traffic.Bytes.Should().BeInRange(size + proxy.Wire.Length, size * 2);
        direct.Traffic.Bytes.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Socks_Proxy_That_Refuses_The_Password_The_Session_Knows()
    {
        // Arrange
        await using var proxy = new TestSocksProxy(User, Pages.Secret);
        using var session = Gateway.Open(Through(proxy.Address, "wrong"));
        var url = Site.NewHost().Url("/");

        // Act
        var answer = await ClientOf(session).GetAsync(url, Ct);

        // Assert
        proxy.Targets.Should().BeEmpty();
        answer.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        session.FailureAt(url)!.Message.Should().Be("The proxy rejected the credentials");
    }

    [Fact]
    public async Task Given_A_Socks_Proxy_That_Reaches_No_Site_The_Session_Knows()
    {
        // Arrange
        await using var proxy = new TestSocksProxy
        {
            Answer = 5
        };

        using var session = Gateway.Open(Through(proxy.Address, null));
        var host = Site.NewHost();

        // Act
        await ClientOf(session).GetAsync(host.Url("/"), Ct);

        // Assert
        session.FailureAt(host.Url("/"))!.Message.Should()
            .Be($"The proxy opened no connection to {host.Name} (SOCKS5 answer 5)");
    }

    [Fact]
    public async Task Given_A_Page_That_Uses_Up_The_Connections_Of_A_Proxy_The_Proxy_Is_Only_Suspected()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            TakesOneConnection = true
        };

        using var session = Gateway.Open(Through(proxy.Address, null));
        var host = Site.NewHost();

        // Act
        await ClientOf(session).GetAsync(host.Url("/"), Ct);
        await ClientOf(session).GetAsync(host.Url("/"), Ct);

        // Assert
        proxy.Requests.Should().ContainSingle();
        NetworkFailures.FaultOf(session.FailureAt(host.Url("/"))!).Should().Be(ProxyFault.Suspect);
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Refused_Host_The_Proxy_Is_Not_Asked(string refused)
    {
        // Arrange
        await using var proxy = new TestSocksProxy();
        using var session = Gateway.Open(Through(proxy.Address, null));
        var url = new Uri($"http://{refused}:{Site.Port}/");

        // Act
        var answer = await ClientOf(session).GetAsync(url, Ct);

        // Assert
        proxy.Targets.Should().BeEmpty();
        answer.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        session.FailureAt(url)!.Error.Code.Should().Be(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_A_System_Proxy_The_Gateway_Leaves_Through_It()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var gateway = await StartAsync(proxy.Address);
        using var session = gateway.Open(Egress.Direct);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        await ClientOf(session, gateway).GetStringAsync(host.Url("/"), Ct);

        // Assert
        proxy.Requests.Should().Equal($"CONNECT {host.Url("/").Authority} HTTP/1.1");
    }

    private static Egress Through(Uri address, string? password) =>
        Egress.Through(EgressProxies.At(address, password is null ? null : User, password));
}
