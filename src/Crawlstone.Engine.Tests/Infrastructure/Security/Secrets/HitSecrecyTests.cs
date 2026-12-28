using Crawlstone.Engine.Search.Endpoints;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Search.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets;

// The hits of a search that scrapes them, with the headers of the caller
public class HitSecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    [Fact]
    public async Task Given_Hits_With_A_Secret_In_Their_Address_No_Log_Span_Or_Warning_Holds_It()
    {
        // Arrange
        var good = Site.NewHost().Answer("/", SiteAnswers.Html("<p>Zirbenholz aus Tirol</p>"));
        var broken = Site.NewHost().Answer("/", SiteAnswers.Reset());
        Uri[] urls =
        [
            good.Url($"/{Secrets.Query}"),
            broken.Url($"/{Secrets.Query}"),
            new($"http://127.0.0.1:{Site.Port}/{Secrets.Query}"),
            new($"http://nowhere.example/{Secrets.Query}")
        ];
        Fixture.Hits = ProviderAnswers.SearXng([.. urls.Select(url => ProviderAnswers.SearXngHit(url.AbsoluteUri))]);

        var headers = new Dictionary<string, string>
        {
            ["X-Kunde"] = Secrets.Header
        };

        var request = new
        {
            query = Secrets.Name,
            scrape = new
            {
                request = new { headers }
            }
        };

        // Act
        var (_, record) = await PostAsync(PostSearchEndpoint.Route, request, 200);

        // Assert
        Leaks.Should().BeEmpty();
        good.Paths.Should().Contain($"/{Secrets.Query}");
        record.Warnings.Should().HaveCount(3);
        TextOf(record).Should().NotContainAny(Hidden);
        broken.Paths.Should().Contain($"/{Secrets.Query}");
        Spans.Should().Contain(line => line.StartsWith("fetch.http"));
    }
}
