using Flint.Features.Proxies;
using Flint.Features.Scraping;
using Flint.Tests.Security.Secrets.Support;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Security.Secrets;

// Chrome is told of the gateway alone, so a proxy's password passes through other hands than for a plain request
public class ProxySecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    private const string User = "anna";

    [Theory]
    [InlineData(true, 200)]
    [InlineData(false, 502)]
    public async Task Given_A_Page_In_The_Browser_Through_A_Proxy_Nothing_Holds_Its_Password(bool isRight, int status)
    {
        // Arrange
        await using var proxy = new TestProxy(User, isRight ? Secrets.Password : "another");
        var site = Site.NewHost().Answer("/", SiteAnswers.Html("<p>Zirbenholz aus Tirol</p>"));
        var details = new ProxyDetails(ProxyScheme.Http, proxy.Address.Host, proxy.Address.Port)
        {
            User = User,
            Password = Secrets.Password
        };

        var request = new
        {
            url = site.Url("/"),
            browser = new { mode = "always" },
            request = new { proxy = "always" }
        };

        // Act
        var id = await Service<ProxyAdministration>().AddAsync(details, Member, Ct);
        var (answer, record) = await PostAsync(PostScrapeEndpoint.Route, request, status);
        await Service<ProxyAdministration>().RemoveAsync(id, Member, Ct);

        // Assert
        Leaks.Should().BeEmpty();
        proxy.Requests.Should().NotBeEmpty();
        answer.Should().NotContain(Secrets.Password);
        TextOf(record).Should().NotContain(Secrets.Password);
    }
}
