using Crawlstone.Engine.Features.Mapping;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Features.Mapping;

public class MapRequestRulesTests : UnitTestBase
{
    [Fact]
    public void Given_Every_Field_Broken_The_Refusal_Names_Them_In_Order()
    {
        // Arrange
        var request = new MapRequest
        {
            Url = new Uri("https://example.org/"),
            Limit = 0,
            TimeoutMs = 0,
            Sitemap = (SitemapMode)9,
            Search = new string('a', 501)
        };

        // Act
        var error = RefusalOf(request);

        // Assert
        error.Details!.Keys.Should().Equal("limit", "search", "sitemap", "timeoutMs");
    }

    private static CrawlstoneError RefusalOf(MapRequest request)
    {
        var refused = Record.Exception(() => MapRequestRules.Check(request));
        refused.Should().BeOfType<CrawlstoneException>();

        return ((CrawlstoneException)refused!).Error;
    }
}
