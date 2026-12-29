using System.Text.Json;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Tests.Scrape.Requests;

public class ScrapeRequestRulesTests : UnitTestBase
{
    private static readonly Uri Page = new("https://example.org/docs");

    [Theory]
    [InlineData("{}")]
    [InlineData("{ \"formats\": [\"markdown\", { \"type\": \"screenshot\", \"format\": \"jpeg\", \"quality\": 80 }] }")]
    [InlineData("{ \"formats\": [{ \"type\": \"json\", \"schema\": {} }] }")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"format\": \"webp\", \"quality\": 80, "
        + "\"viewport\": { \"width\": 7680, \"height\": 4320 } }] }")]
    [InlineData("{ \"formats\": [{ \"type\": \"json\", \"prompt\": \"The price\" }] }")]
    [InlineData("{ \"content\": { \"include\": [\"main > p\", \".price\"], \"exclude\": [\"nav\"] } }")]
    [InlineData("{ \"browser\": { \"mode\": \"never\" } }")]
    [InlineData("{ \"browser\": { \"waitForMs\": 60000 } }")]
    [InlineData("{ \"request\": { \"timeoutMs\": 1000, \"country\": \"at\", \"languages\": [\"de-AT\", \"en\"] } }")]
    [InlineData("{ \"request\": { \"timeoutMs\": 300000, \"headers\": { \"X-Api-Key\": \"geheim\" } } }")]
    [InlineData("{ \"cache\": { \"maxAgeMs\": 0, \"minAgeMs\": 0 } }")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"wait\", \"milliseconds\": 60000 }, { \"type\": \"click\", \"selector\": \"a\", \"all\": true }] } }")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"scroll\", \"amount\": \"max\" }, { \"type\": \"screenshot\", \"quality\": 80 }] } }")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"type\", \"text\": \"\" }, { \"type\": \"press\", \"key\": \"Control+A\" }] } }")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"pdf\", \"format\": \"a4\", \"scale\": 2 }, { \"type\": \"script\", \"source\": \"1\" }] } }")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"Shift+V\" }] } }")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"Insert\" }] } }")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"Control+X\" }] } }")]
    public void Given_What_The_Plan_Allows_Nothing_Is_Refused(string options)
    {
        // Act
        var check = () => ScrapeRequestRules.Check(RequestWith(options));

        // Assert
        check.Should().NotThrow();
    }

    [Theory]
    [InlineData("{ \"formats\": [] }", "formats")]
    [InlineData("{ \"formats\": [null] }", "formats")]
    [InlineData("{ \"formats\": [\"html\", { \"type\": \"html\" }] }", "formats")]
    [InlineData("{ \"formats\": [{ \"type\": \"json\" }] }", "formats")]
    [InlineData("{ \"formats\": [\"question\"] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"fullPage\": true, \"selector\": \"h1\" }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"selector\": \"h1\", \"clip\": { \"x\": 0, \"y\": 0, \"width\": 9, \"height\": 9 } }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"selector\": \" \" }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"clip\": { \"x\": -1, \"y\": 0, \"width\": 9, \"height\": 9 } }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"clip\": { \"x\": 0, \"y\": 0, \"width\": 0, \"height\": 9 } }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"clip\": { \"x\": 0, \"y\": 0, \"width\": 9000, \"height\": 9000 } }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"format\": \"webp\", \"clip\": { \"x\": 0, \"y\": 0, \"width\": 16384, \"height\": 9 } }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"viewport\": { \"width\": 7681, \"height\": 800 } }] }", "formats")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"screenshot\", \"fullPage\": true, \"selector\": \"h1\" }] } }",
        "browser.actions")]
    [InlineData("{ \"formats\": [{ \"type\": \"highlights\", \"query\": \" \" }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"highlights\", \"query\": \"a\", \"maxCharacters\": 99 }] }", "formats")]
    [InlineData("{ \"formats\": [{ \"type\": \"json\", \"schema\": [] }] }", "formats")]
    [InlineData("{ \"formats\": [{ \"type\": \"screenshot\", \"quality\": 80 }] }", "formats")]
    [InlineData("{ \"formats\": [{ \"type\": \"screenshot\", \"format\": \"jpeg\", \"quality\": 101 }] }", "formats")]
    [InlineData(
        "{ \"formats\": [{ \"type\": \"screenshot\", \"viewport\": { \"width\": 239, \"height\": 800 } }] }", "formats")]
    [InlineData("{ \"content\": { \"include\": [\"p[\"] } }", "content.include")]
    [InlineData("{ \"content\": { \"exclude\": [null] } }", "content.exclude")]
    [InlineData("{ \"browser\": { \"mode\": \"never\", \"waitForMs\": 1 } }", "browser.mode")]
    [InlineData("{ \"browser\": { \"mode\": \"never\", \"waitForSelector\": \"p\" } }", "browser.mode")]
    [InlineData("{ \"browser\": { \"mode\": \"never\" }, \"formats\": [\"screenshot\"] }", "browser.mode")]
    [InlineData("{ \"browser\": { \"waitForMs\": -1 } }", "browser.waitForMs")]
    [InlineData("{ \"browser\": { \"waitForSelector\": \" \" } }", "browser.waitForSelector")]
    [InlineData("{ \"browser\": { \"actions\": [null] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"waitForMs\": 1, \"actions\": [{ \"type\": \"wait\", \"milliseconds\": 60000 }] } }",
        "browser.actions")]
    [InlineData("{ \"request\": { \"timeoutMs\": 999 } }", "request.timeoutMs")]
    [InlineData("{ \"request\": { \"timeoutMs\": 300001 } }", "request.timeoutMs")]
    [InlineData("{ \"request\": { \"country\": \"austria\" } }", "request.country")]
    [InlineData("{ \"request\": { \"languages\": [\"de\\r\\nX: 1\"] } }", "request.languages")]
    [InlineData("{ \"request\": { \"headers\": { \"host\": \"a\" } } }", "request.headers")]
    [InlineData("{ \"request\": { \"headers\": { \"Proxy-Authorization\": \"a\" } } }", "request.headers")]
    [InlineData("{ \"request\": { \"headers\": { \"X Y\": \"a\" } } }", "request.headers")]
    [InlineData("{ \"request\": { \"headers\": { \"X\": null } } }", "request.headers")]
    [InlineData("{ \"request\": { \"headers\": { \"X\": \"a\\r\\nHost: b\" } } }", "request.headers")]
    [InlineData("{ \"request\": { \"headers\": { \"X\": \"geheim ü\" } } }", "request.headers")]
    [InlineData("{ \"cache\": { \"maxAgeMs\": -1 } }", "cache.maxAgeMs")]
    [InlineData("{ \"cache\": { \"minAgeMs\": -1 } }", "cache.minAgeMs")]
    [InlineData("{ \"documents\": { \"maxPages\": 0 } }", "documents.maxPages")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"wait\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"wait\", \"milliseconds\": 1, \"selector\": \"a\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"wait\", \"milliseconds\": 60001 }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"click\", \"selector\": \" \" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"Control+V\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"ControlOrMeta+Shift+KeyV\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"Control+v+a\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"Shift+Insert\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"Control+C\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"press\", \"key\": \"Control+Numpad0\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"scroll\", \"amount\": -1 }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"scroll\", \"maxScrolls\": 0 }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"scroll\", \"maxScrolls\": 51 }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"screenshot\", \"format\": \"png\", \"quality\": 80 }] } }",
        "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"screenshot\", \"quality\": 0 }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"screenshot\", \"viewport\": { \"width\": 1, \"height\": 800 } }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"script\", \"source\": \"\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"pdf\", \"format\": \"B0\" }] } }", "browser.actions")]
    [InlineData(
        "{ \"browser\": { \"actions\": [{ \"type\": \"pdf\", \"scale\": 3 }] } }", "browser.actions")]
    public void Given_A_Broken_Rule_The_Refusal_Names_The_Field(string options, string field)
    {
        // Act
        var error = RefusalOf(RequestWith(options));

        // Assert
        error.Code.Should().Be(ErrorCode.InvalidRequest);
        error.Details.Should().ContainSingle();
        error.Details.Should().ContainKey(field);
    }

    [Fact]
    public void Given_Two_Broken_Rules_The_Refusal_Names_Both()
    {
        // Act
        var error = RefusalOf(RequestWith("{ \"formats\": [], \"request\": { \"timeoutMs\": 0 } }"));

        // Assert
        error.Details!.Keys.Should().Equal("formats", "request.timeoutMs");
    }

    [Theory]
    [InlineData(2_048, false)]
    [InlineData(2_049, true)]
    public void Given_A_Long_Selector_To_Wait_For_It_Is_Taken_Up_To_What_Firecrawl_Takes(int length, bool isRefused)
    {
        // Arrange
        var request = RequestWith("{}") with
        {
            Browser = new BrowserOptions
            {
                WaitForSelector = $"#{new string('a', length - 1)}"
            }
        };

        // Act
        var check = () => ScrapeRequestRules.Check(request);

        // Assert
        if (isRefused)
            check.Should().Throw<CrawlstoneException>();
        else
            check.Should().NotThrow();
    }

    [Fact]
    public void Given_Every_Field_Broken_The_Refusal_Names_Them_In_Order_With_One_Message_Each()
    {
        // Arrange
        const string options =
            """
            {
              "documents": { "maxPages": 0 },
              "cache": { "maxAgeMs": -1, "minAgeMs": -1 },
              "request": { "headers": { "Host": "a" }, "timeoutMs": 0, "country": "austria", "languages": [null] },
              "browser": { "mode": "never", "waitForMs": -1, "waitForSelector": "", "actions": [null] },
              "content": { "include": [null, "p["], "exclude": ["p["] },
              "formats": []
            }
            """;

        var request = RequestWith(options) with
        {
            Url = new Uri("docs", UriKind.Relative)
        };

        // Act
        var error = RefusalOf(request);

        // Assert
        error.Message.Should().Be("The URL is not a web address.");
        error.Details!.Select(field => $"{field.Key}: {string.Join('|', field.Value)}").Should().Equal(
            "url: The URL is not a web address.",
            "formats: A request needs between 1 and 20 formats.",
            "content.include: A selector can't be null.",
            "content.exclude: 'p[' is not a CSS selector Crawlstone supports.",
            "browser.mode: Waits, actions, screenshots, viewport and dark mode need a browser, not `never`.",
            "browser.waitForMs: The wait can't be negative.",
            "browser.waitForSelector: The selector must have between 1 and 2048 characters.",
            "browser.actions: An action can't be null.",
            "request.headers: Crawlstone sets `Host` itself.",
            "request.timeoutMs: The timeout must be between 1000 and 300000 milliseconds.",
            "request.country: The country must be a two-letter code, such as `at`.",
            "request.languages: A language must be a tag such as `de` or `de-AT`.",
            "cache.maxAgeMs: An age can't be negative.",
            "cache.minAgeMs: An age can't be negative.",
            "documents.maxPages: At least one page must be read.");
    }

    [Fact]
    public void Given_Wrong_Actions_The_First_Is_Named_By_Its_Place()
    {
        // Arrange
        var request = RequestWith(
            """
            {
              "browser": {
                "waitForMs": 60000,
                "actions": [
                  { "type": "wait", "milliseconds": 1 },
                  { "type": "pdf", "scale": 3 },
                  { "type": "wait" }
                ]
              }
            }
            """);

        // Act
        var error = RefusalOf(request);

        // Assert
        error.Details!.Keys.Should().Equal("browser.actions");
        error.Details["browser.actions"].Should().Equal("actions[1]: The scale must be between 0.1 and 2.");
    }

    [Fact]
    public void Given_A_Selector_That_Looks_Like_A_Placeholder_It_Is_Told_As_Written()
    {
        // Act
        var error = RefusalOf(RequestWith("{ \"content\": { \"include\": [\"{PropertyValue}\"] } }"));

        // Assert
        error.Message.Should().Be("'{PropertyValue}' is not a CSS selector Crawlstone supports.");
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("https://anna@example.org/")]
    [InlineData("https://\u0378.example/")]
    public void Given_A_Url_That_Is_None_Or_Holds_A_User_It_Is_Refused(string url)
    {
        // Act
        var error = RefusalOf(new ScrapeRequest { Url = new Uri(url, UriKind.RelativeOrAbsolute) });

        // Assert
        error.Code.Should().Be(ErrorCode.InvalidRequest);
        error.Details.Should().ContainKey("url");
    }

    [Fact]
    public void Given_A_Url_Over_The_Limit_It_Is_Refused()
    {
        // Act
        var error = RefusalOf(new ScrapeRequest { Url = new Uri($"https://example.org/{new string('a', 4_096)}") });

        // Assert
        error.Details.Should().ContainKey("url");
    }

    [Theory]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://example.org/a")]
    [InlineData("chrome://settings")]
    public void Given_Another_Scheme_The_Address_Is_Refused(string url)
    {
        // Act
        var error = RefusalOf(new ScrapeRequest { Url = new Uri(url) });

        // Assert
        error.Code.Should().Be(ErrorCode.BlockedAddress);
    }

    [Fact]
    public void Given_Headers_Over_8_KB_They_Are_Refused_Without_Quoting_A_Value()
    {
        // Arrange
        var request = new ScrapeRequest
        {
            Url = Page,
            Request = new()
            {
                Headers = new Dictionary<string, string>
                {
                    ["X-Secret"] = new string('s', 8 * 1_024)
                }
            }
        };

        // Act
        var error = RefusalOf(request);

        // Assert
        error.Details.Should().ContainKey("request.headers");
        error.Message.Should().NotContain("sss");
    }

    [Fact]
    public void Given_More_Than_50_Actions_Or_Selectors_They_Are_Refused()
    {
        // Arrange
        var request = new ScrapeRequest
        {
            Url = Page,
            Content = new() { Include = [.. Enumerable.Repeat("p", 51)] },
            Browser = new() { Actions = [.. Enumerable.Repeat(new ScrapeAction(), 51)] }
        };

        // Act
        var error = RefusalOf(request);

        // Assert
        error.Details!.Keys.Should().Equal("content.include", "browser.actions");
    }

    private static ScrapeRequest RequestWith(string options) =>
        JsonSerializer.Deserialize<ScrapeOptions>(options, CrawlstoneJson.Options)!.For(Page);

    private static CrawlstoneError RefusalOf(ScrapeRequest request)
    {
        var refused = Record.Exception(() => ScrapeRequestRules.Check(request));
        refused.Should().BeOfType<CrawlstoneException>();

        return ((CrawlstoneException)refused!).Error;
    }
}
