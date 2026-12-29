using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Firecrawl.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Scrape;

public class CompatOptionsMapperTests : UnitTestBase
{
    private readonly OptionsMapping _mapping = new();

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "formats": [], "headers": null, "timeout": null, "waitFor": null, "parsers": null }""")]
    public async Task Given_Nothing_Set_The_Defaults_Are_Those_Of_The_Native_Api(string sent)
    {
        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);

        // Assert
        var defaults = new ScrapeOptions();
        options.Should().BeEquivalentTo(defaults with
        {
            Content = defaults.Content with
            {
                Base64ImagesInHtml = true
            }
        });
    }

    [Fact]
    public async Task Given_Every_Option_Each_Arrives()
    {
        // Arrange
        const string sent =
            """
            {
              "onlyMainContent": false, "includeTags": ["article"], "excludeTags": [".ad"], "removeBase64Images": false,
              "waitFor": 250, "mobile": true, "blockAds": false, "timeout": 30000, "skipTlsVerification": true,
              "headers": { "X-CuStom": "1" }, "location": { "country": "AT", "languages": ["de-AT"] },
              "maxAge": 604800000, "minAge": 1, "storeInCache": false, "proxy": "basic",
              "viewport": { "width": 800, "height": 600 }, "colorScheme": "dark", "includeFrames": false
            }
            """;

        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);

        // Assert
        options.Content.MainOnly.Should().BeFalse();
        options.Content.Include.Should().Equal("article");
        options.Content.Exclude.Should().Equal(".ad");
        options.Content.RemoveBase64Images.Should().BeFalse();
        options.Browser.WaitForMs.Should().Be(250);
        options.Browser.Mobile.Should().BeTrue();
        options.Browser.BlockAds.Should().BeFalse();
        options.Browser.Viewport.Should().Be(new Viewport(800, 600));
        options.Browser.ColorScheme.Should().Be(PageColors.Dark);
        options.Browser.IncludeFrames.Should().BeFalse();
        options.Request.TimeoutMs.Should().Be(30_000);
        options.Request.SkipTlsVerification.Should().BeTrue();
        options.Request.Headers.Keys.Should().Equal("X-CuStom");
        options.Request.Country.Should().Be("AT");
        options.Request.Languages.Should().Equal("de-AT");
        options.Request.Proxy.Should().Be(ProxyUse.Never);
        options.Cache.MaxAgeMs.Should().Be(604_800_000);
        options.Cache.MinAgeMs.Should().Be(1);
        options.Cache.Store.Should().BeFalse();
    }

    [Theory]
    [InlineData(""" "country": "de" """, "de-DE", "de")]
    [InlineData(""" "country": "BR", "languages": [] """, "pt-BR")]
    [InlineData(""" "country": "BR", "languages": ["en"] """, "en")]
    [InlineData(""" "country": "AQ" """)]
    [InlineData(""" "languages": null """)]
    public async Task Given_A_Country_Alone_Its_Language_Is_Asked_For(string location, params string[] languages)
    {
        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "location": { {{location}} } }""", Ct);

        // Assert
        options.Request.Languages.Should().Equal(languages);
    }

    [Theory]
    [InlineData("null", true)]
    [InlineData("true", true)]
    [InlineData("\"auto\"", true)]
    [InlineData("\"false\"", false)]
    public async Task Given_A_Wish_For_Frames_Only_A_No_Leaves_Them_Out(string sent, bool isIncluded)
    {
        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "includeFrames": {{sent}} }""", Ct);

        // Assert
        options.Browser.IncludeFrames.Should().Be(isIncluded);
    }

    [Fact]
    public async Task Given_The_Headers_Of_A_Browser_Those_Of_The_Connection_Are_Left_Out_With_A_Warning()
    {
        // Arrange
        const string sent =
            """{ "headers": { "connection": "keep-alive", "Host": "a", "Proxy-Connection": "b", "X-Shop": "1" } }""";

        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);
        var warnings = await _mapping.WarningsOfAsync(sent, Ct);

        // Assert
        options.Request.Headers.Should().Equal(new Dictionary<string, string> { ["X-Shop"] = "1" });
        warnings.Should().Equal(
            "Crawlstone sets `connection` itself and ignored yours.", "Crawlstone sets `Host` itself and ignored yours.",
            "Crawlstone sets `Proxy-Connection` itself and ignored yours.");
    }

    [Theory]
    [InlineData("return-partial", "json", "markdown,json")]
    [InlineData("return-partial", "html", "html")]
    [InlineData("fail", "json", "json")]
    public async Task Given_A_Partial_Page_Is_Enough_The_Markdown_Is_There_Without_The_Model(
        string behavior, string format, string expected)
    {
        // Act
        var options = await _mapping.OptionsOfAsync(
            $$"""{ "timeoutBehavior": "{{behavior}}", "formats": [{ "type": "{{format}}"PROMPT }] }"""
                .Replace("PROMPT", format == "json" ? ", \"prompt\": \"x\"" : "", StringComparison.Ordinal),
            Ct);

        // Assert
        string.Join(',', options.Formats.Select(NameOf)).Should().Be(expected);

        static string NameOf(FormatRequest asked) =>
            asked.GetType().Name.Replace("Format", "", StringComparison.Ordinal).ToLowerInvariant();
    }

    [Fact]
    public async Task Given_Numbers_And_Booleans_As_Strings_They_Are_Read()
    {
        // Arrange
        const string sent =
            """
            {
              "timeout": "30000", "maxAge": "0", "waitFor": "250", "mobile": "true", "onlyMainContent": "False",
              "formats": [{ "type": "screenshot", "fullPage": "true" }], "parsers": [{ "type": "pdf", "maxPages": "3" }]
            }
            """;

        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);

        // Assert
        options.Request.TimeoutMs.Should().Be(30_000);
        options.Cache.MaxAgeMs.Should().Be(0);
        options.Browser.WaitForMs.Should().Be(250);
        options.Browser.Mobile.Should().BeTrue();
        options.Content.MainOnly.Should().BeFalse();
        options.Formats.Should().Equal(new ScreenshotFormat { FullPage = true });
        options.Documents.MaxPages.Should().Be(3);
    }

    [Fact]
    public async Task Given_A_Selector_To_Wait_For_It_Is_No_Time()
    {
        // Act
        var options = await _mapping.OptionsOfAsync("""{ "waitFor": "#price" }""", Ct);

        // Assert
        options.Browser.WaitForSelector.Should().Be("#price");
        options.Browser.WaitForMs.Should().Be(0);
    }

    [Fact]
    public async Task Given_Names_And_Objects_Mixed_Every_Format_Is_Read()
    {
        // Arrange
        const string sent =
            """
            {
              "formats": [
                "markdown", { "type": "html" }, "rawHtml", "links", "images", "summary",
                { "fullPage": true, "type": "screenshot" }, { "type": "json", "prompt": "Prices", "unknown": 1 }
              ]
            }
            """;

        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);

        // Assert
        options.Formats.Should().Equal(
            new MarkdownFormat(),
            new HtmlFormat(),
            new RawHtmlFormat(),
            new LinksFormat { IncludeText = false },
            new ImagesFormat { IncludeAlt = false },
            new SummaryFormat(),
            new ScreenshotFormat { FullPage = true },
            new JsonFormat { Prompt = "Prices" }
        );
    }

    [Fact]
    public async Task Given_A_Format_Twice_It_Counts_Once()
    {
        // Act
        var options = await _mapping.OptionsOfAsync("""{ "formats": ["links", { "type": "links" }] }""", Ct);

        // Assert
        options.Formats.Should().Equal(new LinksFormat { IncludeText = false });
    }

    [Theory]
    [InlineData("\"links\"", false)]
    [InlineData("""{ "type": "links", "includeText": false }""", false)]
    [InlineData("""{ "type": "links", "includeText": "true" }""", true)]
    public async Task Given_Links_They_Have_Their_Texts_Only_When_Asked(string format, bool includesText)
    {
        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "formats": [{{format}}] }""", Ct);

        // Assert
        options.Formats.Should().Equal(new LinksFormat { IncludeText = includesText });
    }

    [Theory]
    [InlineData("""{ "type": "images", "detailed": false }""", false)]
    [InlineData("""{ "type": "images", "detailed": true }""", true)]
    [InlineData("""{ "type": "images", "enrich": [] }""", false)]
    [InlineData("""{ "type": "images", "enrich": ["file"] }""", true)]
    [InlineData("""{ "type": "images", "dedupe": "visual" }""", true)]
    [InlineData("""{ "type": "images", "dedupe": "visual", "detailed": false }""", false)]
    public async Task Given_Images_They_Have_Details_When_An_Option_Asks_For_Them(string format, bool includesAlt)
    {
        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "formats": [{{format}}] }""", Ct);

        // Assert
        options.Formats.Should().Equal(new ImagesFormat { IncludeAlt = includesAlt });
    }

    [Fact]
    public async Task Given_The_Name_Of_The_First_Version_The_Screenshot_Shows_The_Full_Page()
    {
        // Act
        var options = await _mapping.OptionsOfAsync("""{ "formats": ["screenshot@fullPage"] }""", Ct);

        // Assert
        options.Formats.Should().Equal(new ScreenshotFormat { FullPage = true });
    }

    [Fact]
    public async Task Given_One_Element_Or_A_Part_The_Screenshot_Shows_It_Without_A_Warning()
    {
        // Arrange
        const string element = """{ "formats": [{ "type": "screenshot", "selector": "h1", "format": "webp", "quality": 80 }] }""";
        const string part =
            """{ "formats": [{ "type": "screenshot", "clip": { "x": 1, "y": 2.5, "width": 30, "height": 40 } }] }""";

        // Act
        var ofElement = await _mapping.OptionsOfAsync(element, Ct);
        var ofPart = await _mapping.OptionsOfAsync(part, Ct);
        var warnings = await _mapping.WarningsOfAsync(part, Ct);

        // Assert
        ofElement.Formats.Should().Equal(
            new ScreenshotFormat { Selector = "h1", Format = ImageFormat.Webp, Quality = 80 });
        ofPart.Formats.Should().Equal(new ScreenshotFormat { Clip = new ImageClip(1, 2.5, 30, 40) });
        warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Quality_For_A_Png_It_Means_Nothing()
    {
        // Arrange
        const string sent = """{ "formats": [{ "type": "screenshot", "format": "png", "quality": 80 }] }""";

        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);

        // Assert
        options.Formats.Should().Equal(new ScreenshotFormat());
    }

    [Fact]
    public async Task Given_A_Quality_Alone_The_Screenshot_Is_A_Jpeg()
    {
        // Act
        var options = await _mapping.OptionsOfAsync("""{ "formats": [{ "type": "screenshot", "quality": 80 }] }""", Ct);

        // Assert
        options.Formats.Should().Equal(new ScreenshotFormat { Format = ImageFormat.Jpeg, Quality = 80 });
    }

    [Theory]
    [InlineData(""" "format": "jpeg" """, ImageFormat.Jpeg, null)]
    [InlineData(""" "format": "png", "quality": 50 """, ImageFormat.Png, null)]
    [InlineData(""" "format": "webp", "quality": 50 """, ImageFormat.Webp, 50)]
    public async Task Given_A_Format_For_The_Picture_Of_An_Action_It_Counts(
        string sent, ImageFormat? format, int? quality)
    {
        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "actions": [{ "type": "screenshot", {{sent}} }] }""", Ct);

        // Assert
        options.Browser.Actions.Should().Equal(new ScreenshotAction { Format = format, Quality = quality });
    }

    [Theory]
    [InlineData("""{ "type": "query", "prompt": "Price?" }""", false)]
    [InlineData("""{ "type": "query", "prompt": "Price?", "mode": "freeform" }""", false)]
    [InlineData("""{ "type": "query", "prompt": "Price?", "mode": "directQuote" }""", true)]
    [InlineData("""{ "type": "question", "question": "Price?" }""", false)]
    [InlineData("""{ "type": "highlights", "query": "Price?" }""", true)]
    public async Task Given_The_Old_Query_It_Is_A_Question_Or_Highlights(string format, bool isQuote)
    {
        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "formats": [{{format}}] }""", Ct);

        // Assert
        options.Formats.Should().Equal(
            isQuote
                ? new HighlightsFormat { Query = "Price?" }
                : new QuestionFormat { Question = "Price?" });
    }

    [Theory]
    [InlineData("changeTracking")]
    [InlineData("branding")]
    [InlineData("audio")]
    [InlineData("video")]
    [InlineData("product")]
    [InlineData("menu")]
    [InlineData("network")]
    [InlineData("parse")]
    [InlineData("pdf")]
    public async Task Given_A_Format_Crawlstone_Does_Not_Build_The_Refusal_Names_It(string format)
    {
        // Act
        var named = await _mapping.RefusalOfAsync($$"""{ "formats": ["markdown", "{{format}}"] }""", Ct);
        var described = await _mapping.RefusalOfAsync($$"""{ "formats": [{ "type": "{{format}}" }] }""", Ct);

        // Assert
        named!.Message.Should().StartWith($"Crawlstone does not support the format `{format}`.");
        named.Details.Should().ContainKey("formats[1]");
        described!.Message.Should().Be(named.Message);
    }

    [Theory]
    [InlineData("""{ "timeout": "soon" }""", "timeout")]
    [InlineData("""{ "timeout": 1.5 }""", "timeout")]
    [InlineData("""{ "mobile": "yes" }""", "mobile")]
    [InlineData("""{ "mobile": 1 }""", "mobile")]
    [InlineData("""{ "waitFor": true }""", "waitFor")]
    [InlineData("""{ "formats": "markdown" }""", "formats")]
    [InlineData("""{ "formats": [1] }""", "formats[0]")]
    [InlineData("""{ "formats": [null] }""", "formats[0]")]
    [InlineData("""{ "formats": [{ "fullPage": true }] }""", "formats[0]")]
    [InlineData("""{ "formats": [{ "type": "screenshot", "format": "gif" }] }""", "formats[0].format")]
    [InlineData("""{ "formats": [{ "type": "query", "prompt": "a", "mode": "quoted" }] }""", "formats[0]")]
    [InlineData("""{ "location": { "country": 1 } }""", "location.country")]
    [InlineData("""{ "includeTags": "article" }""", "includeTags")]
    [InlineData("""{ "headers": ["a"] }""", "headers")]
    [InlineData("""{ "proxy": "fast" }""", "proxy")]
    [InlineData("""{ "parsers": ["docx"] }""", "parsers[0]")]
    [InlineData("""{ "parsers": [{ "type": "pdf", "maxPages": "all" }] }""", "parsers[0].maxPages")]
    [InlineData("""{ "actions": [{ "type": "hover" }] }""", "actions[0]")]
    [InlineData("""{ "actions": ["screenshot"] }""", "actions[0]")]
    [InlineData("""{ "actions": [{ "type": "click", "selector": "a" }, { "type": "click" }] }""", "actions[1]")]
    public async Task Given_A_Value_That_Cannot_Be_Read_The_Refusal_Names_The_Field(string sent, string field)
    {
        // Act
        var refusal = await _mapping.RefusalOfAsync(sent, Ct);

        // Assert
        refusal!.Code.Should().Be(ErrorCode.InvalidRequest);
        refusal.Details!.Keys.Should().Equal(field);
        refusal.Message.Should().NotContain("System.");
    }

    [Fact]
    public async Task Given_Zero_Data_Retention_The_Page_Is_Not_Cached_And_A_Warning_Tells()
    {
        // Arrange
        const string sent = """{ "zeroDataRetention": true, "storeInCache": true }""";

        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);
        var warnings = await _mapping.WarningsOfAsync(sent, Ct);

        // Assert
        options.Cache.Store.Should().BeFalse();
        warnings.Should().ContainSingle();
        warnings[0].Should().Contain("request log keeps the URL");
    }

    [Theory]
    [InlineData("""{ "origin": "dotnet-sdk@1.17.0" }""")]
    [InlineData("""{ "integration": "crm" }""")]
    [InlineData("""{ "auditMetadata": { "user": "1" } }""")]
    [InlineData("""{ "__source": "agent" }""")]
    [InlineData("""{ "threatProtection": { "mode": "off" } }""")]
    [InlineData("""{ "somethingNew": null }""")]
    [InlineData("""{ "redactPII": false, "onlyCleanContent": null, "timeoutBehavior": "fail" }""")]
    [InlineData("""{ "formats": [{ "type": "markdown", "includeLinks": true, "includeImages": true }] }""")]
    [InlineData("""{ "parsers": [{ "type": "pdf", "mode": "auto", "pageMarkers": false }, "image"] }""")]
    public async Task Given_An_Option_That_Changes_Nothing_Here_Nobody_Is_Warned(string sent)
    {
        // Act
        var warnings = await _mapping.WarningsOfAsync(sent, Ct);

        // Assert
        warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData("""{ "somethingNew": 1 }""", "somethingNew")]
    [InlineData("""{ "Authorization: Bearer 1": 1 }""", "Authorization…")]
    [InlineData("""{ "threatProtection": { "mode": "normal" } }""", "threatProtection")]
    [InlineData("""{ "threatProtection": { "blacklist": ["shop.example"] } }""", "threatProtection")]
    [InlineData("""{ "profile": { "name": "shop" } }""", "profile")]
    [InlineData("""{ "redactPII": true }""", "redactPII")]
    [InlineData("""{ "onlyCleanContent": true }""", "onlyCleanContent")]
    [InlineData("""{ "dismissPopups": true }""", "dismissPopups")]
    [InlineData("""{ "formats": [{ "type": "markdown", "sourcePreference": "markdown" }] }""", "markdown.sourcePreference")]
    [InlineData("""{ "formats": [{ "type": "images", "enrich": ["file"] }] }""", "images.enrich")]
    [InlineData("""{ "parsers": [{ "type": "pdf", "mode": "ocr" }] }""", "pdf.mode")]
    public async Task Given_An_Option_That_Would_Change_The_Result_The_Warning_Names_It(string sent, string option)
    {
        // Act
        var warnings = await _mapping.WarningsOfAsync(sent, Ct);

        // Assert
        warnings.Should().Equal($"Crawlstone does not support `{option}` and ignored it.");
    }

    [Theory]
    [InlineData("{}", true, null)]
    [InlineData("""{ "parsers": ["pdf"] }""", true, null)]
    [InlineData("""{ "parsers": [{ "type": "pdf", "maxPages": 7 }] }""", true, 7)]
    [InlineData("""{ "parsers": ["image"] }""", false, null)]
    [InlineData("""{ "parsers": [] }""", false, null)]
    public async Task Given_Parsers_Documents_Are_Read_Only_With_The_Pdf_One(string sent, bool parses, int? pages)
    {
        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);

        // Assert
        options.Documents.Parse.Should().Be(parses);
        options.Documents.ReturnUnread.Should().Be(!parses);
        options.Documents.MaxPages.Should().Be(pages);
    }

    [Theory]
    [InlineData("""{ "type": "pdf", "pages": true }""", true, false)]
    [InlineData("""{ "type": "pdf", "pageMarkdown": true }""", true, false)]
    [InlineData("""{ "type": "pdf", "pageMarkers": true, "pages": false }""", false, true)]
    public async Task Given_Options_For_Pages_The_Pdf_Has_Them_Without_A_Warning(
        string parser, bool hasPages, bool hasMarkers)
    {
        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "parsers": [{{parser}}] }""", Ct);
        var warnings = await _mapping.WarningsOfAsync($$"""{ "parsers": [{{parser}}] }""", Ct);

        // Assert
        options.Documents.Should().Be(new DocumentOptions { Pages = hasPages, PageMarkers = hasMarkers });
        warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData("enhanced")]
    [InlineData("stealth")]
    public async Task Given_A_Proxy_For_The_Site_The_Strong_One_Is_Used(string proxy)
    {
        // Arrange
        _mapping.Proxies.Add(_mapping.Site.Host, new Uri("http://proxy.example:8080"));

        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "proxy": "{{proxy}}" }""", Ct);
        var warnings = await _mapping.WarningsOfAsync($$"""{ "proxy": "{{proxy}}" }""", Ct);

        // Assert
        options.Request.Proxy.Should().Be(ProxyUse.Always);
        warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData("enhanced")]
    [InlineData("stealth")]
    public async Task Given_No_Proxy_The_Strong_One_Is_Auto_With_A_Warning(string proxy)
    {
        // Act
        var options = await _mapping.OptionsOfAsync($$"""{ "proxy": "{{proxy}}" }""", Ct);
        var warnings = await _mapping.WarningsOfAsync($$"""{ "proxy": "{{proxy}}" }""", Ct);

        // Assert
        options.Request.Proxy.Should().Be(ProxyUse.Auto);
        warnings.Should().Equal($"There is no working proxy, so `proxy: {proxy}` was treated as `auto`.");
    }

    [Theory]
    [InlineData("""{ "proxy": "enhanced", "timeout": 1 }""")]
    [InlineData("""{ "proxy": "stealth", "headers": { "Proxy-X: 1": "1" } }""")]
    public async Task Given_A_Request_That_Is_Refused_No_Proxy_Is_Picked(string sent)
    {
        // Act
        var refusal = await _mapping.RefusalOfAsync(sent, Ct);

        // Assert
        refusal!.Code.Should().Be(ErrorCode.InvalidRequest);
        _mapping.Proxies.Picks.Should().Be(0);
    }

    [Fact]
    public async Task Given_Firecrawls_Actions_They_Get_Crawlstones_Names()
    {
        // Arrange
        const string sent =
            """
            {
              "actions": [
                { "type": "wait", "milliseconds": "500" },
                { "type": "click", "selector": "#more", "all": "true" },
                { "type": "write", "text": "Zirbe" },
                { "type": "press", "key": "Enter" },
                { "type": "scroll", "direction": "up", "amount": "300", "maxScrolls": 5 },
                { "type": "screenshot", "fullPage": true },
                { "type": "scrape" },
                { "type": "executeJavascript", "script": "document.title" },
                { "type": "pdf", "format": "A4", "landscape": true }
              ]
            }
            """;

        // Act
        var options = await _mapping.OptionsOfAsync(sent, Ct);

        // Assert
        options.Browser.Actions.Should().Equal(
            new WaitAction { Milliseconds = 500 },
            new ClickAction { Selector = "#more", All = true },
            new TypeAction { Text = "Zirbe" },
            new PressAction { Key = "Enter" },
            new ScrollAction
            {
                Direction = ScrollDirection.Up,
                Amount = new ScrollAmount(ScrollUnit.Pixels, 300),
                MaxScrolls = 5
            },
            new ScreenshotAction { FullPage = true },
            new ScrapeAction(),
            new ScriptAction { Source = "document.title" },
            new PdfAction { Format = "A4", Landscape = true }
        );
    }
}
