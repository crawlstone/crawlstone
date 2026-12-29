using System.Globalization;
using System.Net;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Http;

public class SystemProxyTests : NetworkTestBase
{
    public static TheoryData<string> Refused => RefusedHosts.All;

    [Fact]
    public async Task Given_A_System_Proxy_Both_Schemes_Go_Through_It_By_Connect()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var follower = FollowerBehind(proxy.Address);
        var secure = VisitTo(host.SecureUrl("/")) with
        {
            SkipTls = true
        };

        // Act
        var plain = await follower.FollowAsync(VisitTo(host.Url("/")), EnterFreely, Ct);
        var encrypted = await follower.FollowAsync(secure, EnterFreely, Ct);

        // Assert
        plain.StatusCode.Should().Be(200);
        encrypted.StatusCode.Should().Be(200);
        host.Requests[^1].Protocol.Should().Be("HTTP/2");
        proxy.Requests.Should().Equal(
            $"CONNECT {host.Url("/").Authority} HTTP/1.1",
            $"CONNECT {host.SecureUrl("/").Authority} HTTP/1.1");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_System_Proxy_Over_Tls_No_Proxy_On_The_Way_Reads_An_Https_Request(bool withPoolProxy)
    {
        // Arrange
        await using var system = SecureProxy();
        await using var pool = new TestProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var visit = VisitTo(host.SecureUrl("/"), withPoolProxy ? Through(pool) : null) with
        {
            SkipTls = true,
            Headers = new Dictionary<string, string> { ["Authorization"] = Pages.Secret }
        };

        // Act
        var answer = await FollowerBehind(system.Address).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(200);
        host.Requests[0].Header("Authorization").Should().Be(Pages.Secret);
        pool.Requests.Should().HaveCount(withPoolProxy ? 1 : 0);
        system.Heard.Should().Contain("CONNECT ");
        $"{system.Heard}{pool.Heard}".Should().NotContainAny(Pages.Secret, "Authorization:", "GET ");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Proxy_Over_Tls_The_Certificate_Of_The_Site_Still_Counts(bool isOfThePool)
    {
        // Arrange
        await using var proxy = SecureProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var egress = isOfThePool ? Egress.Through(EgressProxies.At(proxy.Address)) : Egress.Direct;
        var follower = FollowerBehind(isOfThePool ? null : proxy.Address);
        var fetch = () => follower.FollowAsync(VisitTo(host.SecureUrl("/"), egress), EnterFreely, Ct) as Task;

        // Act
        await fetch.Assert.FailsWithAsync(ErrorCode.TlsFailed);

        // Assert
        proxy.Requests.Should().NotBeEmpty();
        host.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Name_Only_The_Proxy_Knows_It_Is_Fetched_Through_It()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.Host("known-to-the-proxy.example").Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        var answer = await FollowerBehind(proxy.Address).FollowAsync(VisitTo(host.Url("/")), EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Refused_Host_The_Proxy_Is_Not_Asked(string host)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var follower = FollowerBehind(proxy.Address);
        var target = new Uri($"http://{host}:{Site.Port}/");
        var start = Site.NewHost().Answer("/", SiteAnswers.Redirect(target));
        var direct = () => follower.FollowAsync(VisitTo(target), EnterFreely, Ct) as Task;
        var redirected = () => follower.FollowAsync(VisitTo(start.Url("/")), EnterFreely, Ct) as Task;

        // Act
        await direct.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
        await redirected.Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        proxy.Requests.Should().Equal($"CONNECT {start.Url("/").Authority} HTTP/1.1");
    }

    [Fact]
    public async Task Given_A_System_Proxy_A_Private_Proxy_May_Look_Up_What_Crawlstone_Does_Not_Know()
    {
        // Arrange
        await using var system = new TestProxy();
        await using var proxy = new TestProxy();
        var url = new Uri($"http://unknown.example:{Site.Port}/");
        var visit = VisitTo(url, Egress.Through(EgressProxies.At(proxy.Address)));

        // Act
        await FollowerBehind(system.Address).FollowAsync(visit, EnterFreely, Ct);

        // Assert
        proxy.Requests.Should().Equal($"GET {url} HTTP/1.1");
    }

    [Fact]
    public async Task Given_A_System_Proxy_With_A_Password_It_Is_Sent()
    {
        // Arrange
        await using var proxy = new TestProxy("crawlstone", Pages.Secret);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var address = new Uri($"http://crawlstone:{Pages.Secret}@{proxy.Address.Authority}");

        // Act
        var answer = await FollowerBehind(address).FollowAsync(VisitTo(host.Url("/")), EnterFreely, Ct);

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    [Theory]
    [InlineData(403, "The proxy opened no connection to {0} (status 403)")]
    [InlineData(407, "The proxy rejected the credentials")]
    [InlineData(502, "The proxy opened no connection to {0} (status 502)")]
    public async Task Given_A_System_Proxy_That_Refuses_The_Fetch_Fails(int status, string message)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            RefuseWith = status
        };

        var host = Site.NewHost();
        var follower = FollowerBehind(proxy.Address);
        var fetch = () => follower.FollowAsync(VisitTo(host.Url("/")), EnterFreely, Ct) as Task;

        // Act
        var error = await fetch.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        host.Requests.Should().BeEmpty();
        error.Message.Should().Be(string.Format(CultureInfo.InvariantCulture, message, host.Name));
    }

    private static TestProxy SecureProxy() =>
        new()
        {
            Certificate = TrustedCertificate.Value
        };

    // One on the internet, which is reached through the system proxy
    private Egress Through(TestProxy proxy)
    {
        const string name = "pool.example";
        Site.Resolver.Answer(name, [IPAddress.Parse("93.184.215.14")]);

        return Egress.Through(EgressProxies.At(new Uri($"http://{name}:{proxy.Address.Port}")));
    }
}
