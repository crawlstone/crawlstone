using System.Text.Json;
using Crawlstone.Engine.Features.Compat;
using Crawlstone.Engine.Tests.Features.Activity.Support;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Scraping.Support;

namespace Crawlstone.Engine.Tests.Features.Compat;

// A secret in a place where nobody expects one. What refuses the request may name the place, and no more
public class CompatSecrecyTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    private static readonly string[] Values = ["\"\"", "5", "{}", "[\"a\"]"];

    // Every way for a caller's headers into Crawlstone
    private static readonly (string Route, string Body)[] Headers =
    [
        (PostCompatScrapeEndpoint.Route, """{ "url": "https://a.test", "headers": HEADERS }"""),
        (PostCompatCrawlEndpoint.Route, """{ "url": "https://a.test", "scrapeOptions": { "headers": HEADERS } }"""),
        (PostCompatCrawlEndpoint.Route, """{ "url": "https://a.test", "webhook": WEBHOOK }"""),
        (PostCompatBatchEndpoint.Route, """{ "urls": ["https://a.test"], "headers": HEADERS }"""),
        (PostCompatBatchEndpoint.Route, """{ "urls": ["https://a.test"], "webhook": WEBHOOK }"""),
        (
            PostCompatSearchEndpoint.Route,
            """{ "query": "a", "scrapeOptions": { "formats": ["markdown"], "headers": HEADERS } }"""
        )
    ];

    public static IEnumerable<TheoryDataRow<string, string>> Lines =>
        from header in Headers
        from value in Values
        select new TheoryDataRow<string, string>(header.Route, BodyOf(header.Body, value));

    public static TheoryData<string, string> Words =>
        new()
        {
            { PostCompatScrapeEndpoint.Route, """{ "url": "https://a.test", "formats": ["LINE"] }""" },
            { PostCompatScrapeEndpoint.Route, """{ "url": "https://a.test", "parsers": ["LINE"] }""" },
            { PostCompatScrapeEndpoint.Route, """{ "url": "https://a.test", "actions": [{ "type": "LINE" }] }""" },
            {
                PostCompatCrawlEndpoint.Route,
                """{ "url": "https://a.test", "scrapeOptions": { "formats": ["LINE"] } }"""
            },
            { PostCompatCrawlEndpoint.Route, """{ "url": "https://a.test", "webhook": "LINE" }""" },
            { PostCompatBatchEndpoint.Route, """{ "urls": ["https://a.test"], "formats": [{ "type": "LINE" }] }""" },
            { PostCompatBatchEndpoint.Route, """{ "urls": ["https://a.test"], "appendToId": "LINE" }""" },
            { PostCompatSearchEndpoint.Route, """{ "query": "a", "sources": ["LINE"] }""" },
            { PostCompatSearchEndpoint.Route, """{ "query": "a", "categories": [{ "type": "LINE" }] }""" },
            { PostCompatSearchEndpoint.Route, """{ "query": "a", "tbs": "LINE" }""" },
            { PostCompatSearchEndpoint.Route, """{ "query": "a", "country": "LINE" }""" },
            { PostCompatSearchEndpoint.Route, """{ "query": "a", "includeDomains": ["LINE"] }""" },
            { PostCompatSearchEndpoint.Route, """{ "query": "a", "excludeDomains": ["LINE"] }""" }
        };

    [Theory]
    [MemberData(nameof(Lines))]
    public async Task Given_A_Header_Line_As_A_Name_Neither_The_Answer_Nor_The_Log_Has_Its_Secret(
        string route, string body)
    {
        // Act
        var refused = await PostAsync(route, body);
        var record = await Host.WaitForRecordAsync(refused.RequestId, Ct);

        // Assert
        refused.ReadAsText().Should().Contain("Authorization");
        refused.ReadAsText().Should().NotContain(Scraping.Secret);
        JsonSerializer.Serialize(record).Should().NotContain(Scraping.Secret);
    }

    [Theory]
    [MemberData(nameof(Words))]
    public async Task Given_A_Header_Line_As_A_Value_Neither_The_Answer_Nor_The_Log_Has_Its_Secret(
        string route, string body)
    {
        // Act
        var refused = await PostAsync(route, body);
        var record = await Host.WaitForRecordAsync(refused.RequestId, Ct);

        // Assert
        record.ErrorMessage.Should().NotBeNullOrEmpty();
        refused.ReadAsText().Should().NotContain(Scraping.Secret);
        JsonSerializer.Serialize(record).Should().NotContain(Scraping.Secret);
    }

    private static string BodyOf(string body, string value) =>
        body
            .Replace("WEBHOOK", """{ "url": "https://b.test", "headers": HEADERS }""")
            .Replace("HEADERS", $$"""{ "LINE": {{value}} }""");

    private async Task<IScenarioResult> PostAsync(string route, string body)
    {
        var key = await IssueKeyAsync();
        var line = $"Authorization: Bearer {Scraping.Secret}";

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body.Replace("LINE", line)).ToUrl(route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(400);
        });
    }
}
