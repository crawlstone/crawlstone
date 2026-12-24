using System.Text.Json;
using Crawlstone.Engine.Features.Compat;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Tests.Features.Activity.Support;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Scraping.Support;

namespace Crawlstone.Engine.Tests.Features.Scraping;

// A header line in the place of a name of a schema that is refused
public class SchemaSecrecyTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    private const string Format = """{ "type": "json", "schema": SCHEMA }""";

    // Every way for a caller's schema into Crawlstone
    private static readonly (string Route, string Body)[] Endpoints =
    [
        (PostScrapeEndpoint.Route, """{ "url": "https://a.test", "formats": [FORMAT] }"""),
        (PostBatchEndpoint.Route, """{ "urls": ["https://a.test"], "scrape": { "formats": [FORMAT] } }"""),
        (PostCrawlEndpoint.Route, """{ "url": "https://a.test", "scrape": { "formats": [FORMAT] } }"""),
        (PostSearchEndpoint.Route, """{ "query": "a", "scrape": { "formats": [FORMAT] } }"""),
        (PostCompatScrapeEndpoint.Route, """{ "url": "https://a.test", "formats": [FORMAT] }"""),
        (PostCompatBatchEndpoint.Route, """{ "urls": ["https://a.test"], "formats": [FORMAT] }"""),
        (PostCompatCrawlEndpoint.Route, """{ "url": "https://a.test", "scrapeOptions": { "formats": [FORMAT] } }"""),
        (PostCompatSearchEndpoint.Route, """{ "query": "a", "scrapeOptions": { "formats": [FORMAT] } }""")
    ];

    // One for each thing that can be wrong with it
    private static readonly string[] Schemas =
    [
        "\"LINE\"",
        """{ "LINE": 5, "type": "text" }""",
        """{ "properties": { "LINE": 5 } }""",
        """{ "properties": { "LINE": { "dependencies": {} } } }""",
        """{ "properties": { "a": { "properties": { "LINE": { "$id": "b" } } } } }""",
        """{ "patternProperties": { "LINE(": {} } }""",
        """{ "properties": { "LINE": {}, "LINE": {} } }""",
        """{ "$ref": "#/$defs/LINE" }""",
        """{ "$defs": { "LINE": { "$ref": "#/$defs/LINE" } } }"""
    ];

    public static IEnumerable<TheoryDataRow<string, string>> Refused =>
        from endpoint in Endpoints
        from schema in Schemas
        select new TheoryDataRow<string, string>(endpoint.Route, BodyOf(endpoint.Body, schema));

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Header_Line_As_A_Name_Neither_The_Answer_Nor_The_Log_Has_Its_Secret(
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

    private static string BodyOf(string body, string schema) =>
        body.Replace("FORMAT", Format.Replace("SCHEMA", schema));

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
