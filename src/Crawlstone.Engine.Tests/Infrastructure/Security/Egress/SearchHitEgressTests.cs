using Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;
using Crawlstone.Engine.Tests.Search.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress;

// A provider's hits are addresses of strangers, and a search may scrape them
public class SearchHitEgressTests(SearchingFixture fixture) : SearchingTestBase(fixture)
{
    [Theory]
    [InlineData("direct")]
    [InlineData("redirected")]
    public async Task Given_Hits_That_Lead_Inside_The_Network_They_Come_Unscraped_And_None_Is_Reached(string way)
    {
        // Arrange
        var host = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<p>{Searching.Text}</p>"));
        var inside = Fixture.Site.AllInside(way);
        var urls = way is "direct" ? inside : host.RedirectingTo(inside);
        var hits = urls.Append(host.Url("/")).Select(url => ProviderAnswers.SearXngHit(url.AbsoluteUri));
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXng([.. hits]));
        var request = new
        {
            query = Searching.Query,
            limit = 100,
            scrape = new { }
        };

        // Act
        var result = await PostAsync(request, 200);
        var web = Body(result)["web"]!.AsArray();
        var warnings = Body(result)["warnings"]!.AsArray().Select(warning => warning!.GetValue<string>()).ToList();

        // Assert
        Fixture.Site.Reached(way).Should().BeEmpty();
        web[^1]!["page"]!["markdown"]!.GetValue<string>().Should().Contain(Searching.Text);
        web.SkipLast(1).Should().OnlyContain(hit => hit!["page"] == null);
        warnings.Should().HaveCount(web.Count - 1);
        warnings.Should().OnlyContain(warning => warning.Contains(RefusedUrls.OffLimits));
        host.PathsIn("to").Should().HaveCount(way is "direct" ? 0 : urls.Count);
    }
}
