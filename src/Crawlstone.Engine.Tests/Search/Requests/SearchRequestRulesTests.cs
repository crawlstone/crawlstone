using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Tests.Search.Requests;

public class SearchRequestRulesTests : UnitTestBase
{
    [Fact]
    public void Given_Every_Field_Broken_The_Refusal_Names_Them_In_Order()
    {
        // Arrange
        var wait = new WaitAction
        {
            Milliseconds = 1
        };

        var headers = new Dictionary<string, string>
        {
            ["Cookie"] = "geheim"
        };

        var browser = new BrowserOptions
        {
            Actions = [wait]
        };

        var options = new RequestOptions
        {
            Headers = headers
        };

        var scrape = new ScrapeOptions
        {
            Browser = browser,
            Request = options
        };

        var request = new SearchRequest
        {
            Query = " ",
            Limit = 0,
            Sources = [],
            TimeRange = new TimeRange(Preset: null),
            Country = "austria",
            Language = "zh-Hans",
            Location = new string('a', 201),
            IncludeDomains = ["a b"],
            ExcludeDomains = ["a b"],
            TimeoutMs = 0,
            Scrape = scrape
        };

        // Act
        var error = RefusalOf(request);

        // Assert
        error.Details!.Keys.Should().Equal(
            "query",
            "limit",
            "sources",
            "timeRange",
            "country",
            "language",
            "location",
            "includeDomains",
            "excludeDomains",
            "timeoutMs",
            "scrape.browser.actions",
            "scrape.request.headers");
    }

    [Fact]
    public void Given_Broken_Scrape_Options_Alone_Their_Fields_Are_Named_Under_Scrape()
    {
        // Arrange
        var options = new RequestOptions
        {
            TimeoutMs = 0
        };

        var scrape = new ScrapeOptions
        {
            Request = options
        };

        var request = new SearchRequest
        {
            Query = "crawlstone",
            Scrape = scrape
        };

        // Act
        var error = RefusalOf(request);

        // Assert
        error.Details!.Keys.Should().Equal("scrape.request.timeoutMs");
    }

    private static CrawlstoneError RefusalOf(SearchRequest request)
    {
        var refused = Record.Exception(() => SearchRequestRules.Check(request));
        refused.Should().BeOfType<CrawlstoneException>();

        return ((CrawlstoneException)refused!).Error;
    }
}
