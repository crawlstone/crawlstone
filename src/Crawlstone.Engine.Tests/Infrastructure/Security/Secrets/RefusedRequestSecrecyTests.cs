using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets;

// A request nobody serves: its answer says what is wrong with it, and never with which value
public class RefusedRequestSecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    [Theory]
    [InlineData("/api/v1/scrape", """{ "url": "ftp://shop.test/?token=SECRET" }""")]
    [InlineData("/api/v1/scrape", """{ "url": "http://127.0.0.1/?token=SECRET" }""")]
    [InlineData("/api/v1/scrape", """{ "url": "http://anna:SECRET@127.0.0.1/" }""")]
    [InlineData("/api/v1/scrape", """{ "url": "http://shop.test/", "request": { "headers": { "A": "SECRET\n" } } }""")]
    [InlineData("/api/v1/search", """{ "query": "a", "scrape": { "request": { "headers": { "A": "SECRET\n" } } } }""")]
    [InlineData("/api/v1/crawls", """{ "url": "http://a.test/", "webhook": { "url": "http://127.0.0.1/SECRET" } }""")]
    [InlineData("/api/v1/crawls", """{ "url": "http://shop.test/", "webhook": { "url": "ftp://shop.test/SECRET" } }""")]
    [InlineData("/api/v1/crawls", """{ "url": "http://a.test/", "webhook": { "url": "http://a:SECRET@a.test/" } }""")]
    [InlineData("/api/v1/batches", """{ "urls": ["ftp://shop.test/?token=SECRET"] }""")]
    [InlineData("/api/v1/map", """{ "url": "http://127.0.0.1/?token=SECRET" }""")]
    [InlineData("/v2/scrape", """{ "url": "http://127.0.0.1/?token=SECRET" }""")]
    [InlineData("/v2/map", """{ "url": "http://anna:SECRET@127.0.0.1/" }""")]
    [InlineData("/v2/crawl", """{ "url": "ftp://shop.test/?token=SECRET" }""")]
    [InlineData("/v2/crawl", """{ "url": "http://a.test/", "webhook": "http://127.0.0.1/SECRET" }""")]
    [InlineData(
        "/v2/batch/scrape",
        """{ "urls": ["http://a.test/"], "webhook": { "url": "http://a:SECRET@a.test/" } }""")]
    [InlineData("/v2/batch/scrape", """{ "urls": ["ftp://shop.test/?token=SECRET"] }""")]
    [InlineData(
        "/v2/search",
        """{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "headers": { "A": "SECRET\n" } } }""")]
    public async Task Given_A_Refused_Request_No_Error_Log_Or_Span_Holds_The_Secret_In_It(string route, string body)
    {
        // Act
        var (error, record) = await PostTextAsync(route, body.Replace("SECRET", Secrets.Token), 400);

        // Assert
        Leaks.Should().BeEmpty();
        error.Should().NotContainAny(Hidden);
        TextOf(record).Should().NotContainAny(Hidden);
    }
}
