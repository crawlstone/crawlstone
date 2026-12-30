using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Dashboard.Jobs.Formats;

namespace Crawlstone.Tests.Jobs.Formats;

public class AskedWordsTests : UnitTestBase
{
    private static JsonElement Json(string json) =>
        JsonSerializer.Deserialize<JsonElement>(json, CrawlstoneJson.Options);

    private static string Said(JobKind kind, string json) => string.Join(' ', AskedWords.Of(kind, Json(json)));

    [Fact]
    public void Given_The_Defaults_Nothing_Is_Said()
    {
        // Arrange
        var request = JsonSerializer.SerializeToElement(
            new CrawlRequest { Url = new Uri("https://docs.example/") }, CrawlstoneJson.Options);

        // Act
        var said = AskedWords.Of(JobKind.Crawl, request);

        // Assert
        said.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Narrowed_Crawl_It_Says_What_Differs()
    {
        // Act
        var said = Said(JobKind.Crawl, """
            { "limit": 500, "maxDepth": 3, "includePaths": ["^/guides", "^/api"],
              "scrape": { "formats": ["markdown", { "type": "screenshot" }] } }
            """);

        // Assert
        said.Should().Be(
            "Up to 500 pages, 3 links deep. Only paths matching ^/guides and ^/api. Takes markdown and screenshots.");
    }

    [Fact]
    public void Given_Every_Option_Each_Is_Said_In_Words()
    {
        // Act
        var said = Said(JobKind.Batch, """
            { "ignoreInvalidUrls": true, "delayMs": 2000, "concurrency": 1,
              "scrape": {
                "content": { "mainOnly": false, "exclude": ["nav"] },
                "browser": { "mode": "always", "waitForMs": 1500, "actions": [{ "type": "click" }],
                             "viewport": { "width": 800, "height": 600 },
                             "colorScheme": "dark", "includeFrames": false },
                "request": { "headers": { "Authorization": "redacted" }, "timeoutMs": 90000, "proxy": "never" },
                "cache": { "maxAgeMs": 0, "store": false },
                "documents": { "maxPages": 5 } } }
            """);

        // Assert
        said.Should().ContainAll(
            "Skips addresses", "Waits 2 s between pages.", "Fetches 1 page at a time.", "Keeps the whole page",
            "Leaves out the parts matching nav.", "Always renders", "Runs 1 action on each page.",
            "Uses a window of 800 × 600.", "Asks for dark colors.", "Leaves out frames.",
            "Sends its own header: Authorization.", "Gives each page 1 min 30 s.", "Never uses a proxy.",
            "Fetches every page anew.", "Doesn't keep pages in the cache.", "Reads at most 5 pages of a document.");
        said.Should().NotContain("redacted");
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    [InlineData("""{ "limit": "many", "scrape": 3 }""")]
    [InlineData("""{ "newThing": true, "scrape": { "formats": [1, {}], "cache": null } }""")]
    public void Given_An_Old_Or_Unknown_Request_It_Still_Reads(string json)
    {
        // Act
        var said = () => AskedWords.Of(JobKind.Crawl, Json(json));

        // Assert
        said().Should().BeEmpty();
    }
}
