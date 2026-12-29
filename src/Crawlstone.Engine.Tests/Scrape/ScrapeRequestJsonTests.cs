using System.Text.Json;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Tests.Scrape;

public class ScrapeRequestJsonTests : UnitTestBase
{
    // Every field of a scrape request
    private const string Example =
        """
        {
          "url": "https://example.org/docs",
          "formats": ["markdown", { "fullPage": true, "type": "screenshot" }, { "type": "json", "schema": {} }],
          "content": { "mainOnly": true, "include": ["article"], "exclude": [".ads"], "removeBase64Images": true },
          "browser": { "mode": "auto", "waitForMs": 0, "waitForSelector": null, "mobile": false, "blockAds": true,
                       "actions": [] },
          "request": { "headers": { "X-Custom": "1" }, "timeoutMs": 60000, "skipTlsVerification": false,
                       "proxy": "auto", "country": null, "languages": [] },
          "cache": { "maxAgeMs": 172800000, "minAgeMs": null, "store": true },
          "documents": { "parse": true, "returnUnread": false, "maxPages": null, "pages": false, "pageMarkers": false }
        }
        """;

    [Fact]
    public void Given_The_Plans_Example_Every_Part_Is_Read()
    {
        // Act
        var request = JsonSerializer.Deserialize<ScrapeRequest>(Example, CrawlstoneJson.Options)!;

        // Assert
        request.Url.Should().Be(new Uri("https://example.org/docs"));
        request.Formats.Should().HaveCount(3);
        request.Formats[0].Should().Be(new MarkdownFormat());
        request.Formats[1].Should().Be(new ScreenshotFormat { FullPage = true });
        request.Formats[2].Should().BeOfType<JsonFormat>();
        request.Content.Include.Should().Equal("article");
        request.Request.Headers.Should().ContainKey("X-Custom");
        request.Cache.MaxAgeMs.Should().Be(172_800_000);
    }

    [Fact]
    public void Given_An_Empty_Object_The_Options_Are_The_Plans_Defaults()
    {
        // Act
        var options = JsonSerializer.Deserialize<ScrapeOptions>("{}", CrawlstoneJson.Options)!;

        // Assert
        options.Formats.Should().Equal(new MarkdownFormat());
        options.Content.MainOnly.Should().BeTrue();
        options.Content.RemoveBase64Images.Should().BeTrue();
        options.Browser.Mode.Should().Be(BrowserMode.Auto);
        options.Browser.BlockAds.Should().BeTrue();
        options.Request.TimeoutMs.Should().Be(60_000);
        options.Request.Proxy.Should().Be(ProxyUse.Auto);
        options.Cache.MaxAgeMs.Should().BeNull();
        options.Cache.Store.Should().BeTrue();
        options.Documents.Parse.Should().BeTrue();
    }

    [Fact]
    public void Given_Only_A_Url_The_Request_Has_The_Defaults_Of_The_Options()
    {
        // Act
        var request = JsonSerializer.Deserialize<ScrapeRequest>(
            "{ \"url\": \"https://example.org/docs\" }", CrawlstoneJson.Options)!;

        // Assert
        request.Should().BeEquivalentTo(new ScrapeOptions().For(new Uri("https://example.org/docs")));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{ \"url\": null }")]
    [InlineData("{ \"url\": \"https://example.org\", \"fromats\": [\"html\"] }")]
    [InlineData("{ \"url\": \"https://example.org\", \"formats\": null }")]
    public void Given_A_Request_Without_A_Url_Or_With_A_Typo_It_Is_Refused(string json)
    {
        // Act
        var read = () => JsonSerializer.Deserialize<ScrapeRequest>(json, CrawlstoneJson.Options);

        // Assert
        read.Should().Throw<JsonException>();
    }

    [Theory]
    [InlineData("{ \"unknown\": 1 }")]
    [InlineData("{ \"content\": { \"mainOnyl\": true } }")]
    [InlineData("{ \"content\": null }")]
    [InlineData("{ \"formats\": [\"video\"] }")]
    [InlineData("{ \"formats\": [{ \"fullPage\": true }] }")]
    [InlineData("{ \"formats\": [{ \"type\": \"screenshot\", \"fulPage\": true }] }")]
    [InlineData("{ \"formats\": [{ \"type\": 5 }] }")]
    [InlineData("{ \"formats\": [{ \"type\": \"html\", \"type\": \"links\" }] }")]
    [InlineData("{ \"formats\": [5] }")]
    [InlineData("{ \"browser\": { \"mode\": 1 } }")]
    [InlineData("{ \"browser\": { \"actions\": [\"scrape\"] } }")]
    [InlineData("{ \"browser\": { \"actions\": [{ \"type\": \"click\" }] } }")]
    public void Given_A_Typo_Or_A_Wrong_Shape_It_Is_Refused(string json)
    {
        // Act
        var read = () => JsonSerializer.Deserialize<ScrapeOptions>(json, CrawlstoneJson.Options);

        // Assert
        read.Should().Throw<JsonException>();
    }

    [Fact]
    public void Given_A_Result_It_Is_Written_In_The_Plans_Shape()
    {
        // Arrange
        var result = new ScrapeResult
        {
            Id = Guid.Empty,
            Url = new Uri("https://example.org/a"),
            FinalUrl = new Uri("https://example.org/a/"),
            StatusCode = 200,
            Fetch = new(
                Rung: FetchRung.ProxyHttp,
                Cache: CacheStatus.Miss,
                CachedAt: null,
                Duration: TimeSpan.FromMilliseconds(412),
                Attempts: [])
        };

        // Act
        var json = JsonSerializer.Serialize(result, CrawlstoneJson.Options);

        // Assert
        json.Should().Contain("\"fetch\":{\"rung\":\"proxyHttp\",\"cache\":\"miss\",\"durationMs\":412,");
        json.Should().Contain("\"finalUrl\":\"https://example.org/a/\"");
        json.Should().NotContain("markdown");
    }
}
