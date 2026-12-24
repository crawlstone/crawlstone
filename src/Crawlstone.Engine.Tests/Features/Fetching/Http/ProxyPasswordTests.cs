using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Http;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Fetching.Http;

// Whom the password of a proxy reaches, whatever a site answers and whatever the proxy passes on
public class ProxyPasswordTests : NetworkTestBase
{
    private const string User = "crawlstone";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Proxy_That_Never_Asks_A_Site_That_Does_Gets_No_Password(bool passesOnEveryHeader)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            PassesOnEveryHeader = passesOnEveryHeader
        };

        var host = Site.NewHost().Answer("/", SiteLogins.Asking());

        // Act
        var answer = await FetchAsync(host.Url("/"), proxy.Address);

        // Assert
        answer.StatusCode.Should().Be(407);
        host.Requests.Should().NotBeEmpty();
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Proxy_That_Never_Asks_A_Used_Connection_Gets_The_Site_No_Password()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var follower = FollowerBehind(systemProxy: null);
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/login", SiteLogins.Asking());

        // Act
        await FetchAsync(host.Url("/"), proxy.Address, follower);
        var answer = await FetchAsync(host.Url("/login"), proxy.Address, follower);

        // Assert
        answer.StatusCode.Should().Be(407);
        host.PasswordsSeen.Should().BeEmpty();
    }

    // Such a proxy cleans the first request of a connection and takes the rest for the site's
    [Fact]
    public async Task Given_A_Proxy_That_Asks_And_Reads_One_Request_A_Site_That_Asks_Gets_No_Password()
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret);
        var follower = FollowerBehind(systemProxy: null);
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/login", SiteLogins.Asking());

        // Act
        await FetchAsync(host.Url("/"), proxy.Address, follower);
        var first = await FetchAsync(host.Url("/login"), proxy.Address, follower);
        var second = await FetchAsync(host.Url("/login"), proxy.Address, follower);

        // Assert
        first.StatusCode.Should().Be(407);
        second.StatusCode.Should().Be(407);
        host.PasswordsSeen.Should().BeEmpty();
    }

    // It is still taken for one that asks, so nothing but the connection keeps the password from the site
    [Fact]
    public async Task Given_A_Proxy_That_Stopped_Asking_A_Site_That_Asks_Gets_No_Password()
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret);
        var follower = FollowerBehind(systemProxy: null);
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/login", SiteLogins.Asking());

        await FetchAsync(host.Url("/"), proxy.Address, follower);

        // Act
        proxy.Asks = false;
        var answer = await FetchAsync(host.Url("/login"), proxy.Address, follower);

        // Assert
        answer.StatusCode.Should().Be(407);
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Tunnel_A_Site_That_Asks_Gets_No_Password()
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret)
        {
            PassesOnEveryHeader = true
        };

        var host = Site.NewHost().Answer("/", SiteLogins.Asking());

        // Act
        var answer = await FetchAsync(host.SecureUrl("/"), proxy.Address);

        // Assert
        answer.StatusCode.Should().Be(407);
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Socks_Proxy_A_Site_That_Asks_Gets_No_Password()
    {
        // Arrange
        await using var proxy = new TestSocksProxy(User, Pages.Secret);
        var host = Site.NewHost().Answer("/", SiteLogins.Asking());

        // Act
        var answer = await FetchAsync(host.Url("/"), proxy.Address);

        // Assert
        answer.StatusCode.Should().Be(407);
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Given_A_Proxy_That_Asks_Every_Page_Comes(bool isSecure, bool keepsConnections)
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret)
        {
            KeepsConnections = keepsConnections
        };

        var follower = FollowerBehind(systemProxy: null);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var url = isSecure ? host.SecureUrl("/") : host.Url("/");

        // Act
        var first = await FetchAsync(url, proxy.Address, follower);
        var second = await FetchAsync(url, proxy.Address, follower);

        // Assert
        first.StatusCode.Should().Be(200);
        second.StatusCode.Should().Be(200);
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Proxy_That_Asked_The_Next_Page_Relies_On_It()
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret);
        var follower = FollowerBehind(systemProxy: null);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        await FetchAsync(host.Url("/"), proxy.Address, follower);
        await FetchAsync(host.Url("/"), proxy.Address, follower);

        // Assert
        proxy.Requests.Should().ContainSingle(request => request.Contains(".invalid"));
    }

    [Fact]
    public async Task Given_A_Proxy_That_Begins_To_Ask_On_A_Used_Connection_The_Page_Comes()
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret)
        {
            Asks = false,
            KeepsConnections = true
        };

        var follower = FollowerBehind(systemProxy: null);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        await FetchAsync(host.Url("/"), proxy.Address, follower);

        // Act
        proxy.Asks = true;
        var answer = await FetchAsync(host.Url("/"), proxy.Address, follower);

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Stopped_Asking_It_Is_Given_The_Password_When_It_Asks_Again()
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret);
        var follower = FollowerBehind(systemProxy: null);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        await FetchAsync(host.Url("/"), proxy.Address, follower);

        proxy.Asks = false;
        await FetchAsync(host.Url("/"), proxy.Address, follower);

        // Act
        proxy.Asks = true;
        var answer = await FetchAsync(host.Url("/"), proxy.Address, follower);

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    // Every proxy is stored with a login, whether it asks for one or not
    private Task<HttpAnswer> FetchAsync(Uri url, Uri proxy, RedirectFollower? follower = null)
    {
        var visit = VisitTo(url, Egress.Through(EgressProxies.At(proxy, User, Pages.Secret))) with
        {
            SkipTls = true
        };

        return (follower ?? FollowerBehind(systemProxy: null)).FollowAsync(visit, EnterFreely, Ct);
    }
}
