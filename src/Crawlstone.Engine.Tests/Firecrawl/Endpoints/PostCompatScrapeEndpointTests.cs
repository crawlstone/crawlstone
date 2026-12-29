using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.Content.Documents.Support;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.TestHost;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class PostCompatScrapeEndpointTests(ScrapingFixture fixture) : CompatTestBase(fixture)
{
    private const string Unvisited = "https://example.org";

    private static readonly string[] PlainMembers = ["markdown", "metadata"];

    private CompatTestData Compat => Data.Of<CompatTestData>();

    [Theory]
    [InlineData("")]
    [InlineData(""", "formats": []""")]
    public async Task Given_No_Format_The_Page_Is_Markdown(string formats)
    {
        // Arrange
        var site = Site();

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}"{{formats}} }""", 200);

        // Assert
        var data = DataOf(result);
        data.Select(member => member.Key).Should().Equal(PlainMembers);
        data["markdown"]!.GetValue<string>().Should().Contain(Scraping.Text);
    }

    [Fact]
    public async Task Given_Every_Format_That_Needs_No_Browser_Each_Has_Firecrawls_Shape()
    {
        // Arrange
        var site = Site();
        var formats = """["markdown", { "type": "html" }, "rawHtml", "links", "images"]""";

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}", "formats": {{formats}} }""", 200);

        // Assert
        var data = DataOf(result);
        data["rawHtml"]!.GetValue<string>().Should().Be(Scraping.Page);
        data["html"]!.GetValue<string>().Should().Contain(Scraping.Text);
        data["links"].Deserialize<string[]>().Should().Equal(site.Url("/next").AbsoluteUri);
        data["images"].Deserialize<string[]>().Should().Equal(site.Url("/a.png").AbsoluteUri);
        data.Should().NotContainKey("linksWithText");
        data.Should().NotContainKey("imageDetails");
    }

    [Theory]
    [InlineData("""["rawBase64"]""", "application/pdf", false)]
    [InlineData("""["rawBase64"]""", "image/png", false)]
    [InlineData("""["rawBase64", "markdown"]""", "image/png", true)]
    [InlineData("""["markdown"], "parsers": []""", "application/pdf", true)]
    public async Task Given_A_File_Nobody_Reads_Its_Bytes_Come_Back(string formats, string type, bool warns)
    {
        // Arrange
        var file = type is "image/png"
            ? [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0xFB]
            : new PdfSources().Line(Scraping.Text, top: 700).Build();
        var site = Fixture.Site.NewHost().Answer("/file", SiteAnswers.Bytes(file, type));

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/file")}}", "formats": {{formats}} }""", 200);

        // Assert
        var data = DataOf(result);
        data["rawBase64"].Deserialize<byte[]>().Should().Equal(file);
        data["metadata"]!["contentType"]!.GetValue<string>().Should().Be(type);
        data.Should().NotContainKey("markdown");
        data.ContainsKey("warning").Should().Be(warns);
    }

    [Fact]
    public async Task Given_Raw_Base64_Beside_Markdown_A_Page_Has_Both()
    {
        // Arrange
        var site = Site();
        var formats = """["markdown", "rawBase64"]""";

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}", "formats": {{formats}} }""", 200);

        // Assert
        var data = DataOf(result);
        Encoding.UTF8.GetString(data["rawBase64"].Deserialize<byte[]>()!).Should().Be(Scraping.Page);
        data["markdown"]!.GetValue<string>().Should().Contain(Scraping.Text);
    }

    [Fact]
    public async Task Given_Links_And_Images_With_Details_Each_Address_Has_Its_Text()
    {
        // Arrange
        var page = """<main><a href="/a">Zirbe</a><a href="/b"></a><img src="/a.png" alt="Bild"><img src="/b.png"></main>""";
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(page));
        var formats = """[{ "type": "links", "includeText": true }, { "type": "images", "detailed": true }]""";

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}", "formats": {{formats}} }""", 200);

        // Assert
        var data = DataOf(result);
        var (first, second) = (site.Url("/a"), site.Url("/b"));
        data["links"].Deserialize<string[]>().Should().Equal(first.AbsoluteUri, second.AbsoluteUri);
        data["linksWithText"]!.ToJsonString().Should().Be(
            $$"""[{"url":"{{first}}","text":"Zirbe"},{"url":"{{second}}","text":""}]""");
        data["imageDetails"]!.ToJsonString().Should().Be(
            $$"""[{"url":"{{first}}.png","alt":"Bild"},{"url":"{{second}}.png","alt":null}]""");
    }

    [Fact]
    public async Task Given_Contacts_And_Attributes_Each_Has_Firecrawls_Shape()
    {
        // Arrange
        var page = """<main data-id="7"><p>+43 512 123456, a@example.at</p></main>""";
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(page));
        var attributes = """{ "type": "attributes", "selectors": [{ "selector": "main", "attribute": "data-id" }] }""";
        var formats = $"""["emails", "phoneNumbers", {attributes}]""";

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}", "formats": {{formats}} }""", 200);

        // Assert
        var data = DataOf(result);
        data["emails"].Deserialize<string[]>().Should().Equal("a@example.at");
        data["phoneNumbers"].Deserialize<string[]>().Should().Equal("+43512123456");
        data["attributes"]!.ToJsonString().Should().Be(
            """[{"selector":"main","attribute":"data-id","values":["7"]}]""");
    }

    [Theory]
    [InlineData(""" "formats": ["branding"] """)]
    [InlineData(""" "actions": [{ "type": "hover" }] """)]
    [InlineData(""" "timeout": 1 """)]
    public async Task Given_Options_That_Are_Refused_The_Record_Names_The_Page(string options)
    {
        // Arrange
        var url = $"{Unvisited}/refused";

        // Act
        var result = await PostAsync($$"""{ "url": "{{url}}", {{options}} }""", 400);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Target.Should().Be(url);
        record.Host.Should().Be("example.org");
        record.Outcome.Should().Be(RequestOutcome.Failed);
        record.ErrorCode.Should().Be("invalid_request");
    }

    [Fact]
    public async Task Describes_The_Scrape_In_Flat_Metadata()
    {
        // Arrange
        var site = Site();
        var url = site.Url("/").AbsoluteUri.TrimEnd('/');

        // Act
        var result = await PostAsync($$"""{ "url": "{{url}}" }""", 200);

        // Assert
        var metadata = MetadataOf(result);
        metadata["sourceURL"]!.GetValue<string>().Should().Be(url);
        metadata["url"]!.GetValue<string>().Should().Be($"{url}/");
        metadata["statusCode"]!.GetValue<int>().Should().Be(200);
        metadata["contentType"]!.GetValue<string>().Should().StartWith("text/html");
        metadata["scrapeId"]!.GetValue<string>().Should().Be(result.RequestId.ToString());
        metadata["proxyUsed"]!.GetValue<string>().Should().Be("basic");
        metadata["cacheState"]!.GetValue<string>().Should().Be("miss");
        metadata["creditsUsed"]!.GetValue<int>().Should().Be(1);
        metadata.Should().NotContainKey("error");
        metadata.Should().NotContainKey("cachedAt");
    }

    [Fact]
    public async Task Given_Meta_Tags_They_Join_The_Metadata_And_None_Replaces_A_Known_Name()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Compat.PageWithMetadata));

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}" }""", 200);

        // Assert
        var metadata = MetadataOf(result);
        metadata["title"]!.GetValue<string>().Should().Be("Zirbenholz");
        metadata["description"]!.GetValue<string>().Should().Be("Möbel aus Zirbe");
        metadata["language"]!.GetValue<string>().Should().Be("de");
        metadata["keywords"]!.GetValue<string>().Should().Be("zirbe, holz");
        metadata["robots"]!.GetValue<string>().Should().Be("index");
        metadata["ogTitle"]!.GetValue<string>().Should().Be("Zirbe");
        metadata["ogDescription"]!.GetValue<string>().Should().Be("Aus den Alpen");
        metadata["ogImage"]!.GetValue<string>().Should().Contain("zirbe.png");
        metadata["ogSiteName"]!.GetValue<string>().Should().Be("Tischlerei");
        metadata["twitter:card"]!.GetValue<string>().Should().Be("summary");
        metadata["theme-color"]!.GetValue<string>().Should().Be("#fff");
        metadata["rating"].Deserialize<string[]>().Should().Equal("a", "b");
        metadata["statusCode"]!.GetValue<int>().Should().Be(200);
        metadata.Should().NotContainKey("error");
    }

    [Fact]
    public async Task Given_A_Page_That_Says_More_Of_Itself_Each_Has_The_Name_The_Sdks_Read()
    {
        // Arrange
        var page = SiteAnswers.Html(Compat.PageWithMetadata).With("ETag", "\"z1\"");
        var site = Fixture.Site.NewHost().Answer("/", page);

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}" }""", 200);

        // Assert
        var metadata = MetadataOf(result);
        metadata["ogLocale"]!.GetValue<string>().Should().Be("de_AT");
        metadata["ogLocaleAlternate"].Deserialize<string[]>().Should().Equal("de_DE", "fr_FR");
        metadata["publishedTime"]!.GetValue<string>().Should().Be("2026-01-02");
        metadata["modifiedTime"]!.GetValue<string>().Should().Be("2026-01-03");
        metadata["articleTag"]!.GetValue<string>().Should().Be("holz, alpen");
        metadata["dcDate"]!.GetValue<string>().Should().Be("2026");
        metadata["favicon"]!.GetValue<string>().Should().Be(site.Url("/zirbe.ico").AbsoluteUri);
        metadata["alternates"]![0]!["href"]!.GetValue<string>().Should().Be(site.Url("/fr").AbsoluteUri);
        metadata["headings"]![0]!.ToJsonString().Should().Be("""{"level":1,"text":"Preisliste"}""");
        metadata["jsonLd"]![0]!["@type"]!.GetValue<string>().Should().Be("Product");
        metadata["etag"]!.GetValue<string>().Should().Be("\"z1\"");
        metadata["markdownSource"]!.GetValue<string>().Should().Be("html-conversion");
    }

    [Fact]
    public async Task Given_Markdown_Without_Links_And_Images_The_Rest_Of_The_Page_Has_Them()
    {
        // Arrange
        const string html = """<p>Zur <a href="/zirbe">Zirbe</a> <img src="data:image/png;base64,AA=="></p>""";
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(html));
        const string formats = """[{ "type": "markdown", "includeLinks": false, "includeImages": false }, "html"]""";

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}", "formats": {{formats}} }""", 200);

        // Assert
        var data = DataOf(result);
        data["markdown"]!.GetValue<string>().Trim().Should().Be("Zur Zirbe");
        data["html"]!.GetValue<string>().Should().ContainAll("<a href", "data:image/png");
        data["warning"].Should().BeNull();
    }

    [Fact]
    public async Task Given_The_Page_In_The_Cache_The_Metadata_Say_Since_When()
    {
        // Arrange
        var site = Site();
        var body = $$"""{ "url": "{{site.Url("/")}}" }""";
        await PostAsync(body, 200);

        // Act
        var result = await PostAsync(body, 200);

        // Assert
        var metadata = MetadataOf(result);
        metadata["cacheState"]!.GetValue<string>().Should().Be("hit");
        metadata["cachedAt"]!.GetValue<string>().Should().EndWith("Z");
        site.Paths.Count(path => path == "/").Should().Be(1);
    }

    [Fact]
    public async Task Given_An_Error_Page_Of_The_Site_The_Scrape_Succeeded()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Page, 404));

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}" }""", 200);

        // Assert
        var metadata = MetadataOf(result);
        metadata["statusCode"]!.GetValue<int>().Should().Be(404);
        metadata["error"]!.GetValue<string>().Should().Be("Not Found");
    }

    [Fact]
    public async Task Given_Options_Crawlstone_Does_Not_Have_One_Warning_Names_Them_All()
    {
        // Arrange
        var site = Site();
        var body = $$"""{ "url": "{{site.Url("/")}}", "redactPII": true, "formats": ["markdown", "summary"] }""";

        // Act
        var result = await PostAsync(body, 200);

        // Assert
        var warning = DataOf(result)["warning"]!.GetValue<string>();
        warning.Should().Contain("`redactPII`");
        warning.Should().Contain("`summary`");
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ ")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("\"https://example.org\"")]
    [InlineData("{}")]
    [InlineData("""{ "url": null }""")]
    [InlineData("""{ "url": " " }""")]
    [InlineData("""{ "url": 5 }""")]
    [InlineData("""{ "url": "/docs" }""")]
    [InlineData("""{ "url": "https://example.org", "url": "https://example.com" }""")]
    [InlineData("""{ "url": "https://example.org", "headers": { "X-A": null } }""")]
    [InlineData("""{ "url": "https://example.org", "includeTags": [null] }""")]
    [InlineData("""{ "url": "https://example.org", "formats": ["branding"] }""")]
    public async Task Given_A_Broken_Request_It_Is_Refused_And_Recorded(string body)
    {
        // Act
        var result = await PostAsync(body, 400);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        result.Assert.CompatError("INVALID_REQUEST");
        record.ErrorCode.Should().Be("invalid_request");
    }

    [Theory]
    [InlineData(""" "timeout": 1 """, "timeout")]
    [InlineData(""" "timeout": 300001 """, "timeout")]
    [InlineData(""" "waitFor": 60001 """, "waitFor")]
    [InlineData(""" "waitFor": -1 """, "waitFor")]
    [InlineData(""" "viewport": { "width": 100, "height": 600 } """, "viewport")]
    [InlineData(""" "waitFor": 60000, "actions": [{ "type": "wait", "milliseconds": 1 }] """, "actions")]
    [InlineData(""" "includeFrames": "some" """, "includeFrames")]
    [InlineData(""" "timeoutBehavior": "wait" """, "timeoutBehavior")]
    [InlineData(""" "waitFor": "" """, "waitFor")]
    [InlineData(""" "includeTags": ["a["] """, "includeTags")]
    [InlineData(""" "excludeTags": ["a["] """, "excludeTags")]
    [InlineData(""" "headers": { "X-Name": "Zürich" } """, "headers")]
    [InlineData(""" "location": { "country": "Austria" } """, "location.country")]
    [InlineData(""" "location": { "languages": ["?"] } """, "location.languages")]
    [InlineData(""" "maxAge": -1 """, "maxAge")]
    [InlineData(""" "minAge": -1 """, "minAge")]
    [InlineData(""" "parsers": [{ "type": "pdf", "maxPages": 0 }] """, "parsers")]
    [InlineData(""" "formats": ["json"] """, "formats")]
    [InlineData(""" "formats": ["attributes"] """, "formats")]
    [InlineData(""" "formats": [{ "type": "attributes", "selectors": [null] }] """, "formats")]
    [InlineData(
        """ "formats": [{ "type": "attributes", "selectors": [{ "selector": "a[", "attribute": "id" }] }] """,
        "formats")]
    public async Task Given_A_Value_Out_Of_Range_The_Refusal_Has_Firecrawls_Name_For_It(string option, string field)
    {
        // Act
        var result = await PostAsync($$"""{ "url": "{{Unvisited}}", {{option}} }""", 400);

        // Assert
        result.Assert.CompatRefusal(field);
        result.ReadAsText().Should().NotContain("waitForMs");
    }

    [Theory]
    [InlineData(""" "waitFor": "a\ud800" """)]
    [InlineData(""" "formats": ["\ud800"] """)]
    [InlineData(""" "formats": [{ "type": "\udc00" }] """)]
    [InlineData(""" "proxy": "\ud800" """)]
    [InlineData(""" "headers": { "X-\ud800": "1" } """)]
    [InlineData(""" "origin": "\ud800" """)]
    public async Task Given_Half_A_Surrogate_Pair_The_Request_Is_Refused(string option)
    {
        // Act
        var result = await PostAsync($$"""{ "url": "{{Unvisited}}", {{option}} }""", 400);

        // Assert
        result.Assert.CompatError("INVALID_REQUEST");
    }

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("file:///etc/passwd")]
    public async Task Given_An_Address_Crawlstone_Never_Visits_It_Is_Refused(string url)
    {
        // Act
        var result = await PostAsync($$"""{ "url": "{{url}}" }""", 400);

        // Assert
        result.Assert.CompatError("BLOCKED_ADDRESS");
    }

    [Fact]
    public async Task Given_A_Model_Format_Alone_The_Answer_Is_400_Which_No_Client_Repeats()
    {
        // Arrange
        var formats = """[{ "type": "json", "schema": { "type": "object" } }]""";

        // Act
        var result = await PostAsync($$"""{ "url": "{{Unvisited}}", "formats": {{formats}} }""", 400);

        // Assert
        result.Assert.CompatError("LLM_UNAVAILABLE");
    }

    [Fact]
    public async Task Given_Only_The_Cache_And_No_Entry_The_Answer_Is_404()
    {
        // Arrange
        var site = Site();

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}", "minAge": 1 }""", 404);

        // Assert
        result.Assert.CompatError("SCRAPE_NO_CACHED_DATA");
        site.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData(""", "headers": { "X-A": "1" }""")]
    [InlineData(""", "formats": ["screenshot"]""")]
    [InlineData(""", "maxAge": 0""")]
    public async Task Given_A_Lockdown_And_No_Entry_The_Site_Never_Hears_Of_The_Request(string options)
    {
        // Arrange
        var site = Site();

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}", "lockdown": true{{options}} }""", 404);

        // Assert
        result.Assert.CompatError("SCRAPE_LOCKDOWN_CACHE_MISS");
        site.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData(""" "lockdown": true """)]
    [InlineData(""" "minAge": 1 """)]
    public async Task Given_Only_The_Cache_A_Page_Past_The_Default_Age_Will_Do(string option)
    {
        // Arrange
        var site = Site();
        await PostAsync($$"""{ "url": "{{site.Url("/")}}" }""", 200);
        Fixture.Clock.Advance(TimeSpan.FromDays(3));

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/")}}", {{option}} }""", 200);

        // Assert
        MetadataOf(result)["cacheState"]!.GetValue<string>().Should().Be("hit");
        site.Paths.Count(path => path == "/").Should().Be(1);
    }

    [Fact]
    public async Task Given_A_File_Crawlstone_Cannot_Read_The_Answer_Names_Its_Type()
    {
        // Arrange
        var archive = SiteAnswers.Bytes([80, 75, 5, 6, 0, 0], "application/x-rar-compressed");
        var site = Fixture.Site.NewHost().Answer("/a.rar", archive);

        // Act
        var result = await PostAsync($$"""{ "url": "{{site.Url("/a.rar")}}" }""", 422);

        // Assert
        var sentence = result.Assert.CompatError("UNPROCESSABLE");
        sentence.Should().Contain("application/x-rar-compressed");
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/x-www-form-urlencoded")]
    [InlineData("application/json; charset=utf-8")]
    public async Task Given_Any_Content_Type_The_Json_Is_Read(string contentType)
    {
        // Arrange
        var site = Site();

        // Act & Assert
        await PostAsync($$"""{ "url": "{{site.Url("/")}}" }""", 200, contentType);
    }

    [Fact]
    public async Task Given_No_Key_The_Site_Is_Not_Visited()
    {
        // Arrange
        var site = Site();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Json(new { url = site.Url("/") }).ToUrl(PostCompatScrapeEndpoint.Route);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        result.Assert.CompatError("UNAUTHORIZED");
        site.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Records_The_Scrape_Like_One_Of_The_Native_Api()
    {
        // Arrange
        var site = Site();
        var body = $$"""{ "url": "{{site.Url("/")}}", "headers": { "Cookie": "{{Scraping.Secret}}" } }""";

        // Act
        var result = await PostAsync(body, 200);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Scrape);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
        record.Host.Should().Be(site.Name);
        record.Options.Should().Contain("Cookie");
        record.Options.Should().NotContain(Scraping.Secret);
    }

    [Fact]
    public async Task Given_A_Caller_That_Leaves_The_Fetch_Stops_And_The_Record_Says_Cancelled()
    {
        // Arrange
        var key = await IssueKeyAsync();
        var visit = new HeldVisit();
        var site = Fixture.Site.NewHost().Answer("/", visit.AnswerAsync);
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var client = Host.GetTestClient();
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {key.Secret.Reveal()}");

        // Act
        var call = client.PostAsJsonAsync(PostCompatScrapeEndpoint.Route, new { url = site.Url("/") }, leaving.Token);
        await visit.Arrived.WaitAsync(Ct);
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => call);

        // Assert
        await visit.Left.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        var record = await Host.WaitForRecordOfHostAsync(site.Name, Ct);
        record.Outcome.Should().Be(RequestOutcome.Cancelled);
    }

    private static JsonObject DataOf(IScenarioResult result)
    {
        var body = Body(result);
        body["success"]!.GetValue<bool>().Should().BeTrue();

        return body["data"]!.AsObject();
    }

    private static JsonObject MetadataOf(IScenarioResult result) => DataOf(result)["metadata"]!.AsObject();
}
