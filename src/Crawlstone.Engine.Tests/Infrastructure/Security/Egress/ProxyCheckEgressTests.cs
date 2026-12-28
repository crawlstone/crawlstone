using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;
using Crawlstone.Engine.Tests.Proxies.Support;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress;

// The test of a proxy dials an address of a list from outside, and has it ask for a page
public class ProxyCheckEgressTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    private const string Allowed = "127.0.0.1";

    private const string OffLimits = "The proxy's address is off limits: it is private or Crawlstone's own";

    [Theory]
    [MemberData(nameof(RefusedHosts.All), MemberType = typeof(RefusedHosts))]
    public async Task Given_A_Proxy_Inside_The_Network_Nobody_Allowed_It_Is_Not_Dialed(string host)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var address = new Uri($"http://{host}:{proxy.Address.Port}");
        Settings.AllowedPrivateHosts = [];

        // Act
        var test = await TestAsync(address, TestPage.Url("/ip"));

        // Assert
        proxy.Requests.Should().BeEmpty();
        test.Outcome.Should().Be(ProxyTestOutcome.Failed);
        test.Message.Should().Be(OffLimits);
    }

    [Fact]
    public async Task Given_A_Proxy_Whose_Name_Turned_Private_Since_It_Was_Added_It_Is_Not_Dialed()
    {
        // Arrange
        const string name = "proxy.example";
        await using var proxy = new TestProxy();
        Site.Resolver.AnswerPublic(name);
        var id = await AddAsync(DetailsOf(new Uri($"http://{name}:{proxy.Address.Port}")));
        Site.Resolver.AnswerPrivate(name);
        SetTestPage();

        // Act
        var test = await Proxies.TestAsync(id, Ct);

        // Assert
        proxy.Requests.Should().BeEmpty();
        test.Outcome.Should().Be(ProxyTestOutcome.Failed);
        test.Message.Should().Be(OffLimits);
    }

    [Theory]
    [MemberData(nameof(RefusedHosts.All), MemberType = typeof(RefusedHosts))]
    public async Task Given_A_Test_Page_Inside_The_Network_Nobody_Is_Asked_For_It(string host)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var page = Site.InsideAt(host, "page");

        // Act
        var test = await TestAsync(proxy.Address, page);

        // Assert
        proxy.Requests.Should().BeEmpty();
        Site.IsReached(page).Should().BeFalse();
        test.Outcome.Should().Be(ProxyTestOutcome.Unknown);
    }

    [Theory]
    [MemberData(nameof(RefusedHosts.All), MemberType = typeof(RefusedHosts))]
    public async Task Given_A_Test_Page_That_Redirects_Inside_The_Network_Nobody_Follows(string host)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var inside = Site.InsideAt(host, "redirected");
        var page = Site.NewHost().Answer("/", SiteAnswers.Redirect(inside));

        // Act
        var test = await TestAsync(proxy.Address, page.Url("/"));

        // Assert
        Site.IsReached(inside).Should().BeFalse();
        page.Paths.Should().Contain("/");
        proxy.Requests.Should().NotBeEmpty();
        proxy.Requests.Should().OnlyContain(request => request.Contains(page.Name));
        test.Outcome.Should().Be(ProxyTestOutcome.Unknown);
    }

    // The page comes last, or the worker tests the new proxy as well
    private async Task<ProxyTest> TestAsync(Uri address, Uri page)
    {
        var id = await AddAsync(DetailsOf(address));
        Settings.TestUrl = page.AbsoluteUri;

        return await Proxies.TestAsync(id, Ct);
    }

    public override ValueTask DisposeAsync()
    {
        Settings.AllowedPrivateHosts = [Allowed];
        return base.DisposeAsync();
    }
}
