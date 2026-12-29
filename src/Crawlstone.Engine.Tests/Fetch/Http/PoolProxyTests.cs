using System.Net;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Http.Support;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Fetch.Http;

public class PoolProxyTests : NetworkTestBase
{
    private const int LargePage = 100_000;

    public static TheoryData<string> Refused => RefusedHosts.All;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Proxy_Of_The_Pool_The_Request_Goes_Through_It(bool isSecure)
    {
        // Arrange
        await using var proxy = new TestProxy("crawlstone", Pages.Secret);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var egress = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", Pages.Secret));
        var visit = VisitTo(isSecure ? host.SecureUrl("/") : host.Url("/"), egress) with
        {
            SkipTls = true
        };

        // Act
        var answer = await FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(200);
        proxy.Requests[^1].Should().StartWith(isSecure ? "CONNECT" : $"GET {host.Url("/")}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_Requests_That_Share_A_Connection_Each_Counts_Its_Own_Traffic(bool isSecure)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            KeepsConnections = true
        };

        var host = Site.NewHost()
            .Answer("/large", SiteAnswers.Html(new string('x', LargePage)))
            .Answer("/small", SiteAnswers.Html(Pages.Page));

        var egress = Egress.Through(EgressProxies.At(proxy.Address));
        var follower = FollowerBehind(systemProxy: null);
        var large = VisitTo(UrlOf("/large"), egress) with { SkipTls = true };
        var small = VisitTo(UrlOf("/small"), egress) with { SkipTls = true };

        // Act
        await follower.FollowAsync(large, EnterFreely, Ct);
        await follower.FollowAsync(small, EnterFreely, Ct);

        // Assert
        large.Traffic.Bytes.Should().BeInRange(LargePage, LargePage * 2);
        small.Traffic.Bytes.Should().BeInRange(Pages.Page.Length, LargePage / 2);

        Uri UrlOf(string path) => isSecure ? host.SecureUrl(path) : host.Url(path);
    }

    // They share nothing, so none can get what another one moved
    [Fact]
    public async Task Given_A_Proxy_With_A_Password_Plain_Requests_At_Once_Count_Their_Own_Traffic()
    {
        // Arrange
        await using var proxy = new TestProxy("crawlstone", Pages.Secret);
        var asked = new TaskCompletionSource();
        var gate = new TaskCompletionSource();
        var unfinished = SiteAnswers.Unfinished(new string('x', LargePage), gate.Task);
        var follower = FollowerBehind(systemProxy: null);
        var egress = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", Pages.Secret));
        var site = Site.NewHost().Answer("/", AnswerAsync);
        var other = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var large = VisitTo(site.Url("/"), egress);
        var small = VisitTo(other.Url("/"), egress);

        // Act
        var loading = follower.FollowAsync(large, EnterFreely, Ct);
        await asked.Task.WaitAsync(Ct);
        await follower.FollowAsync(small, EnterFreely, Ct);
        gate.SetResult();
        await loading;

        // Assert
        large.Traffic.Bytes.Should().BeInRange(LargePage, LargePage * 2);
        small.Traffic.Bytes.Should().BeInRange(Pages.Page.Length, LargePage / 2);

        Task AnswerAsync(HttpContext context)
        {
            asked.SetResult();
            return unfinished(context);
        }
    }

    [Fact]
    public async Task Given_A_Private_Proxy_It_Gets_No_Name_Crawlstone_Does_Not_Know()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var visit = VisitTo(new Uri("http://intranet.example/"), Egress.Through(EgressProxies.At(proxy.Address)));
        var fetch = () => FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct) as Task;

        // Act
        await fetch.Assert.FailsWithAsync(ErrorCode.DnsFailed);

        // Assert
        proxy.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_No_Proxy_Of_The_Pool_No_Traffic_Is_Counted()
    {
        // Arrange
        await using var system = new TestProxy();
        var visit = VisitTo(Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page)).Url("/"));

        // Act
        await FollowerBehind(system.Address).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        system.Requests.Should().ContainSingle();
        visit.Traffic.Bytes.Should().Be(0);
    }

    [Fact]
    public async Task Given_An_Open_Tunnel_Another_Password_Does_Not_Get_To_Use_It()
    {
        // Arrange
        await using var proxy = new TestProxy("crawlstone", Pages.Secret);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var follower = FollowerBehind(systemProxy: null);
        var right = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", Pages.Secret));
        var wrong = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", "wrong"));
        var insecure = VisitTo(host.SecureUrl("/"), right) with
        {
            SkipTls = true
        };

        await follower.FollowAsync(insecure, EnterFreely, Ct);
        var fetch = () => follower.FollowAsync(insecure with { Egress = wrong }, EnterFreely, Ct) as Task;

        // Act
        await fetch.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        host.Requests.Should().ContainSingle();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Proxy_That_Refuses_The_Password_The_Fetch_Fails(bool isSecure)
    {
        // Arrange
        await using var proxy = new TestProxy("crawlstone", Pages.Secret);
        var host = Site.NewHost();
        var egress = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", "wrong"));
        var url = isSecure ? host.SecureUrl("/") : host.Url("/");
        var follower = FollowerBehind(systemProxy: null);
        var fetch = () => follower.FollowAsync(VisitTo(url, egress), EnterFreely, Ct) as Task;

        // Act & Assert
        await fetch.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Opens_A_Tunnel_Without_A_Reason_It_Is_Open()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            NamesNoReason = true
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var visit = VisitTo(host.SecureUrl("/"), Egress.Through(EgressProxies.At(proxy.Address))) with
        {
            SkipTls = true
        };

        // Act
        var answer = await FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_An_Http_Proxy_Entered_As_Socks5_Its_Password_Is_Not_Blamed()
    {
        // Arrange
        await using var proxy = new HttpOnlyProxy();

        // Act
        var fault = await FaultOfAsync(Site.NewHost().Url("/"), proxy.Address);

        // Assert
        fault.Should().Be(ProxyFault.Unreachable);
    }

    // Such an address has colons of its own, so without brackets a proxy can't find the port
    [Fact]
    public async Task Given_A_Site_At_An_IPv6_Address_The_Tunnel_Is_Asked_For_In_Brackets()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var egress = Egress.Through(EgressProxies.At(proxy.Address));
        var network = NetworkBehind(systemProxy: null, new NetworkClock(TimeProvider.System));
        var site = new DnsEndPoint("2606:4700::1111", Site.Port);

        // Act
        await network.FindFailureAsync(site, egress, Ct);

        // Assert
        proxy.Requests.Should().Equal($"CONNECT [2606:4700::1111]:{Site.Port} HTTP/1.1");
    }

    [Fact]
    public async Task Given_A_Private_Proxy_Behind_A_System_Proxy_It_Is_Dialed_Directly()
    {
        // Arrange
        await using var system = new TestProxy();
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var egress = Egress.Through(EgressProxies.At(proxy.Address));

        // Act
        await FollowerBehind(system.Address).FollowAsync(VisitTo(host.Url("/"), egress), EnterFreely, Ct);

        // Assert
        proxy.Requests.Should().ContainSingle();
        system.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Private_Proxy_Nobody_Allowed_It_Is_Not_Reached()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var egress = Egress.Through(new EgressProxy(proxy.Address, null, null));
        var follower = FollowerBehind(systemProxy: null);
        var fetch = () => follower.FollowAsync(VisitTo(Site.NewHost().Url("/"), egress), EnterFreely, Ct) as Task;

        // Act
        var error = await fetch.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        proxy.Requests.Should().BeEmpty();
        error.Message.Should().Be("The proxy's address is off limits: it is private or Crawlstone's own");
    }

    [Theory]
    [InlineData(false, 407, ProxyFault.WrongPassword)]
    [InlineData(true, 407, ProxyFault.WrongPassword)]
    [InlineData(false, 502, ProxyFault.RefusedSite)]
    [InlineData(true, 502, ProxyFault.RefusedSite)]
    [InlineData(false, 429, ProxyFault.RefusedSite)]
    [InlineData(true, 429, ProxyFault.RefusedSite)]
    [InlineData(true, 403, ProxyFault.RefusedSite)]
    public async Task Given_A_Proxy_That_Refuses_The_Fault_Is_Its_Own(bool isSecure, int status, ProxyFault expected)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            RefuseWith = status
        };

        var host = Site.NewHost();
        var url = isSecure ? host.SecureUrl("/") : host.Url("/");

        // Act
        var fault = await FaultOfAsync(url, proxy.Address);

        // Assert
        fault.Should().Be(expected);
    }

    [Theory]
    [InlineData("http", false)]
    [InlineData("http", true)]
    [InlineData("socks5", false)]
    public async Task Given_A_Dead_Proxy_The_Site_Is_Not_Blamed(string scheme, bool isSecure)
    {
        // Arrange
        var host = Site.NewHost();
        var url = isSecure ? host.SecureUrl("/") : host.Url("/");

        // Act
        var fault = await FaultOfAsync(url, new Uri($"{scheme}://127.0.0.1:{DeadPorts.Next()}"));

        // Assert
        fault.Should().Be(ProxyFault.Unreachable);
    }

    [Theory]
    [InlineData("http", false)]
    [InlineData("http", true)]
    [InlineData("socks5", false)]
    public async Task Given_A_Proxy_That_Takes_Connections_And_Closes_Them_It_Failed(string scheme, bool isSecure)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            ClosesAtOnce = true
        };

        var host = Site.NewHost();
        var url = isSecure ? host.SecureUrl("/") : host.Url("/");

        // Act
        var fault = await FaultOfAsync(url, new Uri($"{scheme}://{proxy.Address.Authority}"));

        // Assert
        fault.Should().Be(ProxyFault.Unreachable);
    }

    [Fact]
    public async Task Given_A_Site_That_Is_Down_Itself_Its_502_Is_Its_Own_Answer()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Status(502));
        var visit = VisitTo(host.Url("/"), Egress.Through(EgressProxies.At(proxy.Address)));

        // Act
        var answer = await FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(502);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Site_That_Asks_For_A_Proxy_Password_It_Is_Its_Own_Answer(bool isSecure)
    {
        // Arrange
        await using var proxy = new TestProxy("crawlstone", Pages.Secret);
        var host = Site.NewHost().Answer("/", ProxyLogin());
        var egress = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", Pages.Secret));
        var visit = VisitTo(isSecure ? host.SecureUrl("/") : host.Url("/"), egress) with
        {
            SkipTls = true
        };

        // Act
        var answer = await FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(407);
    }

    [Fact]
    public async Task Given_A_Proxy_Without_Tunnels_To_The_Site_A_407_Of_The_Site_Is_Its_Own_Answer()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", ProxyLogin());
        await using var proxy = new TestProxy("crawlstone", Pages.Secret)
        {
            ForbidTunnelsWith = 403,
            SecurePort = host.SecureUrl("/").Port
        };

        var egress = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", Pages.Secret));

        // Act
        var answer = await FollowerBehind(systemProxy: null)
            .FollowAsync(VisitTo(host.Url("/"), egress), EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(407);
    }

    [Fact]
    public async Task Given_A_Proxy_Without_Tunnels_To_The_Site_A_Wrong_Password_Shows_All_The_Same()
    {
        // Arrange
        await using var proxy = new TestProxy("crawlstone", Pages.Secret)
        {
            ForbidTunnelsWith = 403
        };

        // Act
        var fault = await FaultOfAsync(Site.NewHost().Url("/"), proxy.Address);

        // Assert
        fault.Should().Be(ProxyFault.WrongPassword);
    }

    [Fact]
    public async Task Given_A_Password_That_Was_Right_A_Moment_Ago_Its_Refusal_Is_Only_A_Suspicion()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var follower = FollowerBehind(systemProxy: null);
        var egress = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", Pages.Secret));
        var visit = VisitTo(Site.NewHost().SecureUrl("/"), egress) with
        {
            SkipTls = true
        };

        await follower.FollowAsync(visit, EnterFreely, Ct);
        proxy.RefuseWith = 407;

        // Act
        var refused = visit with
        {
            Url = Site.NewHost().SecureUrl("/")
        };

        var failure = (CrawlstoneException)(await Record.ExceptionAsync(
            () => follower.FollowAsync(refused, EnterFreely, Ct)))!;

        // Assert
        NetworkFailures.FaultOf(failure).Should().Be(ProxyFault.Suspect);
        NetworkFailures.FaultBehind(failure).Should().Be(ProxyFault.WrongPassword);
    }

    [Fact]
    public async Task Given_A_Site_That_Breaks_Off_And_A_Proxy_With_One_Connection_Neither_Is_Certain()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            TakesOneConnection = true
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Reset());

        // Act
        var fault = await FaultOfAsync(host.Url("/"), proxy.Address);

        // Assert
        fault.Should().Be(ProxyFault.Suspect);
    }

    [Theory]
    [InlineData(403, 502)]
    [InlineData(405, 503)]
    [InlineData(407, 504)]
    [InlineData(403, 429)]
    public async Task Given_A_Proxy_Without_Tunnels_To_The_Site_The_Sites_Error_Stands(int refusal, int status)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            ForbidTunnelsWith = refusal
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page, status));
        var visit = VisitTo(host.Url("/"), Egress.Through(EgressProxies.At(proxy.Address)));

        // Act
        var answer = await FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(status);
        answer.Body.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(403)]
    [InlineData(407)]
    public async Task Given_A_Proxy_Without_Tunnels_To_The_Site_Its_Own_429_Is_Not_The_Sites(int refusal)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            ForbidTunnelsWith = refusal,
            RefuseWith = 429
        };

        // Act
        var fault = await FaultOfAsync(Site.NewHost().Url("/"), proxy.Address);

        // Assert
        fault.Should().Be(ProxyFault.RefusedSite);
    }

    [Fact]
    public async Task Given_A_Proxy_Without_Tunnels_And_A_Site_Whose_Https_Never_Answers_Its_429_Stands()
    {
        // Arrange
        using var full = new FullListener();
        await using var proxy = new TestProxy
        {
            ForbidTunnelsWith = 403,
            SecurePort = full.Port
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Status(429));
        var visit = VisitTo(host.Url("/"), Egress.Through(EgressProxies.At(proxy.Address)));

        // Act
        var answer = await FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(429);
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Refused_Host_A_Proxy_Of_The_Pool_Is_Not_Asked(string host)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var egress = Egress.Through(EgressProxies.At(proxy.Address));
        var follower = FollowerBehind(systemProxy: null);
        var visit = VisitTo(new Uri($"http://{host}:{Site.Port}/"), egress);
        var fetch = () => follower.FollowAsync(visit, EnterFreely, Ct) as Task;

        // Act
        await fetch.Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        proxy.Requests.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Proxy_With_A_Password_Its_Text_Does_Not_Show_It()
    {
        // Arrange
        var egress = Egress.Through(new EgressProxy(new Uri("http://proxy.example:3128"), "crawlstone", Pages.Secret));

        // Act
        var text = egress.ToString();

        // Assert
        text.Should().NotContain(Pages.Secret);
        text.Should().Contain("proxy.example:3128");
    }

    // What a proxy says to a client that has not proven itself
    private static RequestDelegate ProxyLogin() =>
        SiteAnswers.Status(407).With("Proxy-Authenticate", "Basic realm=\"proxy\"");

    private async Task<ProxyFault?> FaultOfAsync(Uri url, Uri proxy)
    {
        var visit = VisitTo(url, Egress.Through(EgressProxies.At(proxy)));
        var exception = await Record.ExceptionAsync(
            () => FollowerBehind(systemProxy: null).FollowAsync(visit, EnterFreely, Ct));

        return NetworkFailures.FaultOf((CrawlstoneException)exception!);
    }
}
