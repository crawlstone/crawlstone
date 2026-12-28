using Crawlstone.Engine.Proxies.Storage;
using Crawlstone.Engine.Proxies.ValueObjects;
using Crawlstone.Engine.Scrape.Endpoints;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets;

// Chrome is told of the gateway alone, so a proxy's password passes through other hands than for a plain request
public class ProxySecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture), IAsyncLifetime
{
    private Guid _proxy;

    private ProxyAdministration Proxies => Service<ProxyAdministration>();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData(true, 200)]
    [InlineData(false, 502)]
    public async Task Given_A_Page_In_The_Browser_Through_A_Proxy_Nothing_Holds_Its_Password(bool isRight, int status)
    {
        // Arrange
        await using var proxy = new TestProxy(Secrets.ProxyUser, isRight ? Secrets.Password : "another");
        var site = Site.NewHost().Answer("/", SiteAnswers.Html("<p>Zirbenholz aus Tirol</p>"));
        var details = new ProxyDetails(ProxyScheme.Http, proxy.Address.Host, proxy.Address.Port)
        {
            User = Secrets.ProxyUser,
            Password = Secrets.Password
        };

        var request = new
        {
            url = site.Url("/"),
            browser = new { mode = "always" },
            request = new { proxy = "always" }
        };

        // Act
        _proxy = await Proxies.AddAsync(details, Member, Ct);
        var (answer, record) = await PostAsync(PostScrapeEndpoint.Route, request, status);

        // Assert
        Leaks.Should().BeEmpty();
        proxy.Requests.Should().NotBeEmpty();
        answer.Should().NotContainAny(Hidden);
        TextOf(record).Should().NotContainAny(Hidden);
    }

    // Also after a failure, or the next test's pages go through it
    public async ValueTask DisposeAsync()
    {
        if (_proxy != Guid.Empty) await Proxies.RemoveAsync(_proxy, Member, CancellationToken.None);
    }
}
