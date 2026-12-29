using System.Text;
using System.Text.Json;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Firecrawl.Parse;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.Content.Documents.Support;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class PostCompatParseEndpointTests(ScrapingFixture fixture) : ParseTestBase(fixture)
{
    private const string WordType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    private static readonly string[] PlainMembers = ["markdown", "metadata"];

    [Fact]
    public async Task Given_No_Options_The_File_Is_Markdown_And_Has_A_Name_Instead_Of_An_Address()
    {
        // Act
        var result = await ParseAsync(Scraping.Page, "page.html", "text/html", options: null, 200);

        // Assert
        var data = DataOf(result);
        data.Select(member => member.Key).Should().Equal(PlainMembers);
        data["markdown"]!.GetValue<string>().Should().Contain(Scraping.Text);

        var metadata = data["metadata"]!.AsObject();
        metadata["title"]!.GetValue<string>().Should().Be(Scraping.Title);
        metadata["sourceFile"]!.GetValue<string>().Should().Be("page.html");
        metadata["scrapeId"]!.GetValue<string>().Should().Be(result.RequestId.ToString());
        metadata.Should().NotContainKeys("url", "sourceURL", "proxyUsed", "cacheState", "error");
    }

    [Fact]
    public async Task Given_Every_Format_Relative_Addresses_Stay_And_Nothing_Is_Fetched()
    {
        // Arrange
        var site = Site();
        var address = site.Url("/a.png").AbsoluteUri;
        var page = $"""
            <head><link rel="stylesheet" href="{address}"></head><body><p>{Scraping.Text}</p><img src="{address}">
            <iframe src="{address}"></iframe><script src="{address}"></script><a href="/next">Weiter</a></body>
            """;
        var options = """{ "formats": ["markdown", "html", "rawHtml", "links", "images"] }""";

        // Act
        var result = await ParseAsync(page, "page.html", "text/html", options, 200);

        // Assert
        var data = DataOf(result);
        data["rawHtml"]!.GetValue<string>().Should().Be(page);
        data["html"]!.GetValue<string>().Should().Contain(Scraping.Text);
        data["links"].Deserialize<string[]>().Should().Equal("/next");
        data["images"].Deserialize<string[]>().Should().Equal(address);
        site.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("a.pdf", "application/pdf")]
    [InlineData("upload", null)]
    public async Task Given_A_Pdf_Its_Pages_Are_Read(string name, string? type)
    {
        // Arrange
        var file = new PdfSources()
            .Line("Pump manual", 100)
            .Page()
            .Line("Second part", 100)
            .Build();

        // Act
        var result = await ParseAsync(file, name, type, """{ "parsers": [{ "type": "pdf", "maxPages": 1 }] }""", 200);

        // Assert
        var markdown = MarkdownOf(result);
        markdown.Should().Contain("Pump manual");
        markdown.Should().NotContain("Second part");
    }

    [Theory]
    [InlineData(WordType)]
    [InlineData("application/octet-stream")]
    public async Task Given_A_Word_Document_Its_Text_Is_Read(string type)
    {
        // Arrange
        var file = WordSources.Of(WordSources.Styled(WordSources.Heading, "Seals"));

        // Act
        var result = await ParseAsync(file, "Pump.DOCX", type, options: null, 200);

        // Assert
        MarkdownOf(result).Should().Contain("# Seals");
    }

    [Fact]
    public async Task Given_A_Workbook_Its_Sheets_Are_Tables()
    {
        // Arrange
        var file = ExcelSources.Of(("Prices", [ExcelSources.Row(ExcelSources.Text("Seal"), ExcelSources.Number("7"))]));

        // Act
        var result = await ParseAsync(file, "prices.xlsx", type: null, options: null, 200);

        // Assert
        MarkdownOf(result).Should().Be("## Prices\n\n| Seal | 7 |\n| --- | --- |\n");
    }

    [Fact]
    public async Task Given_A_Presentation_Its_Slides_Are_Read()
    {
        // Arrange
        var file = PowerPointSources.Of([PowerPointSources.Text(null, "Seals")]);

        // Act
        var result = await ParseAsync(file, "talk.pptx", type: null, options: null, 200);

        // Assert
        MarkdownOf(result).Should().Be("## Slide 1\n\nSeals\n");
    }

    [Theory]
    [InlineData("a.html", "text/plain; charset=utf-8", "<b>x</b>", "**x**")]
    [InlineData("a.json", "application/octet-stream", "{}", "```json")]
    [InlineData("a.xml", "text/xml", "<a/>", "```xml")]
    [InlineData("a.md", "application/octet-stream", "[x](y)", "[x](y)")]
    [InlineData("a.csv", "text/csv", "a,b", "a,b")]
    [InlineData("notes", "text/plain", "[x]", "[x]")]
    [InlineData("a.txt", null, "[x]", "[x]")]
    public async Task Given_A_Text_File_Its_Type_Or_Its_Name_Says_What_It_Is(
        string name, string? type, string text, string expected)
    {
        // Act
        var result = await ParseAsync(text, name, type, options: null, 200);

        // Assert
        MarkdownOf(result).Should().StartWith(expected);
    }

    [Theory]
    [InlineData("a.odt", "application/vnd.oasis.opendocument.text", "PK\u0003\u0004 mimetype")]
    [InlineData("a.rtf", "application/octet-stream", "{\\rtf1 x}")]
    [InlineData("a.png", null, "\u0089PNG\r\n\u001a\n\0")]
    [InlineData("a.exe", "application/x-geheim", "MZ")]
    public async Task Given_A_File_Crawlstone_Cannot_Read_The_Answer_Tells_What_It_Reads(
        string name, string? type, string text)
    {
        // Act
        var result = await ParseAsync(text, name, type, options: null, 422);

        // Assert
        var sentence = result.Assert.CompatError("UNSUPPORTED_FILE_TYPE");
        sentence.Should().Contain("PDF, DOCX");
        sentence.Should().NotContain("geheim");
    }

    [Theory]
    [InlineData("""{ "actions": [{ "type": "wait", "milliseconds": 1 }] }""", "actions")]
    [InlineData("""{ "waitFor": 5 }""", "waitFor")]
    [InlineData("""{ "waitFor": "#app" }""", "waitFor")]
    [InlineData("""{ "location": { "country": "AT" } }""", "location")]
    [InlineData("""{ "mobile": true }""", "mobile")]
    [InlineData("""{ "proxy": "stealth" }""", "proxy")]
    [InlineData("""{ "formats": ["markdown", "screenshot"] }""", "formats[1]")]
    [InlineData("""{ "formats": [{ "type": "changeTracking" }] }""", "formats[0]")]
    [InlineData("""{ "timeout": 300001 }""", "timeout")]
    [InlineData("""{ "timeoutBehavior": "x" }""", "timeoutBehavior")]
    [InlineData("""{ "formats": ["screenshot@fullPage"] }""", "formats[0]")]
    [InlineData("""{ "includeTags": ["a["] }""", "includeTags")]
    public async Task Given_An_Option_No_File_Can_Have_It_Is_Refused_And_Recorded(string options, string field)
    {
        // Act
        var result = await ParseAsync(Scraping.Page, "page.html", "text/html", options, 400);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        result.Assert.CompatRefusal(field);
        record.Kind.Should().Be(RequestKind.Parse);
        record.Target.Should().Be("page.html");
        record.ErrorCode.Should().Be("invalid_request");
    }

    [Fact]
    public async Task Given_Options_Without_Effect_On_A_File_They_Are_Taken()
    {
        // Arrange
        var options = """
            {
              "actions": [], "waitFor": 0, "mobile": false, "location": null, "proxy": "auto", "maxAge": 5,
              "headers": { "X-A": "b" }, "blockAds": true, "origin": "js-sdk@4.61.0", "redactPII": true
            }
            """;

        // Act
        var result = await ParseAsync(Scraping.Page, "page.html", "text/html", options, 200);

        // Assert
        var warning = DataOf(result)["warning"]!.GetValue<string>();
        warning.Should().Be("Crawlstone does not support `redactPII` and ignored it.");
    }

    [Theory]
    [InlineData("{ ")]
    [InlineData("[]")]
    [InlineData("""{ "formats": 5 }""")]
    public async Task Given_Options_That_Are_No_Json_Object_They_Are_Refused(string options)
    {
        // Act
        var result = await ParseAsync(Scraping.Page, "page.html", "text/html", options, 400);

        // Assert
        result.Assert.CompatError("INVALID_REQUEST");
    }

    [Fact]
    public async Task Given_The_Formats_Of_A_Scrape_They_Are_There()
    {
        // Arrange
        const string page = "<p class='a' id='b'>Call +43 1 2345678 or a@b.example, <a href='/x'>more</a></p>";
        const string options =
            """
            {
              "formats": [
                "rawBase64", "emails", "phoneNumbers", { "type": "links", "includeText": true },
                { "type": "attributes", "selectors": [{ "selector": "p", "attribute": "id" }] }
              ]
            }
            """;

        // Act
        var data = DataOf(await ParseAsync(page, "a.html", "text/html", options, 200));

        // Assert
        data["rawBase64"]!.GetValue<string>().Should().Be(Convert.ToBase64String(Encoding.UTF8.GetBytes(page)));
        data["emails"].Deserialize<string[]>().Should().Equal("a@b.example");
        data["phoneNumbers"]!.AsArray().Should().ContainSingle();
        data["attributes"]![0]!["values"].Deserialize<string[]>().Should().Equal("b");
        data["linksWithText"]![0]!["text"]!.GetValue<string>().Should().Be("more");
    }

    [Fact]
    public async Task Given_A_Pdf_Its_Pages_Can_Come_One_By_One()
    {
        // Arrange
        var file = new PdfSources()
            .Line("First part", 100)
            .Page()
            .Line("Second part", 100)
            .Build();
        const string options = """{ "parsers": [{ "type": "pdf", "pages": true, "pageMarkers": true }] }""";

        // Act
        var data = DataOf(await ParseAsync(file, "a.pdf", "application/pdf", options, 200));

        // Assert
        data["pages"]!.AsArray().Should().HaveCount(2);
        data["markdown"]!.GetValue<string>().Should().Contain("<!-- page 2 -->");
    }

    [Fact]
    public async Task Given_No_Room_For_Another_File_The_Caller_Is_To_Come_Back()
    {
        // Arrange
        var room = Host.Services.GetRequiredService<UploadRoom>();
        var person = new Caller(CallerKind.User, null, "Anna Gruber");
        var key = new Caller(CallerKind.ApiKey, Guid.CreateVersion7(Fixture.Clock.GetUtcNow()), "Other");
        using var first = room.Take(person, UploadRoom.MaxBytesOfKey);
        using var second = room.Take(key, UploadRoom.MaxBytesOfKey);

        // Act
        var result = await ParseAsync(Scraping.Page, "page.html", "text/html", options: null, 429);

        // Assert
        result.Assert.CompatError("RATE_LIMITED");
        result.Context.Response.Headers.RetryAfter.ToString().Should().Be("5");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Given_Not_One_File_The_Form_Is_Refused(int files)
    {
        // Arrange
        var form = new MultipartFormDataContent
        {
            { PlainField("{}"), "options" }
        };

        for (var index = 0; index < files; index++)
        {
            form.Add(FileOf([65], "text/plain"), "file", "a.txt");
        }

        // Act
        var result = await SendAsync(form, 400);

        // Assert
        result.Assert.CompatRefusal("file");
    }

    [Fact]
    public async Task Given_An_Empty_File_It_Is_Refused()
    {
        // Act
        var result = await ParseAsync("", "a.txt", "text/plain", options: null, 400);

        // Assert
        result.Assert.CompatRefusal("file");
    }

    [Fact]
    public async Task Given_More_Fields_Than_Any_Client_Sends_The_Form_Is_Refused()
    {
        // Arrange
        var form = new MultipartFormDataContent();

        for (var index = 0; index < 30; index++)
        {
            form.Add(FileOf([65], "text/plain"), "other", "a.txt");
        }

        // Act
        var result = await SendAsync(form, 400);

        // Assert
        result.Assert.CompatError("INVALID_REQUEST");
    }

    [Theory]
    [InlineData("application/json", """{ "uploadRef": "a" }""")]
    [InlineData("multipart/form-data", "x")]
    [InlineData("multipart/form-data; boundary=b", "--b\r\nContent-Disposition: form-data; name=\"file\"")]
    public async Task Given_No_Readable_Form_The_Request_Is_Refused_In_Firecrawls_Shape(string type, string body)
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(PostCompatParseEndpoint.Route);
            scenario.WithRequestHeader("content-type", type);
            scenario.WithRequestHeader("Authorization", $"Bearer {key.Secret.Reveal()}");
            scenario.StatusCodeShouldBe(400);
        });

        // Assert
        result.Assert.CompatError("INVALID_REQUEST");
    }

    [Fact]
    public async Task Given_A_File_Past_The_Limit_Of_A_Page_It_Is_Refused()
    {
        // Arrange
        var limits = Host.Services.GetRequiredService<IOptionsMonitor<FetchingOptions>>().CurrentValue;
        var file = new byte[limits.MaxBodyMegabytes * 1024 * 1024 + 1];

        // Act
        var result = await ParseAsync(file, "a.pdf", "application/pdf", options: null, 413);

        // Assert
        result.Assert.CompatError("TOO_LARGE");
    }

    [Theory]
    [InlineData("../../etc/pump.html", "pump.html")]
    [InlineData("C:\\files\\pump.html", "pump.html")]
    [InlineData("Käse 🧀.html", "Käse 🧀.html")]
    [InlineData("dir/", "upload")]
    public async Task Given_A_Name_With_A_Path_Only_Its_End_Is_Told(string sent, string told)
    {
        // Act
        var result = await ParseAsync(Scraping.Page, sent, "text/html", options: null, 200);

        // Assert
        DataOf(result)["metadata"]!["sourceFile"]!.GetValue<string>().Should().Be(told);
    }

    [Fact]
    public async Task Given_A_Very_Long_Name_Its_End_Is_Kept()
    {
        // Arrange
        var name = $"{new string('a', 2_000)}.md";

        // Act
        var result = await ParseAsync("x", name, type: null, options: null, 200);

        // Assert
        DataOf(result)["metadata"]!["sourceFile"]!.GetValue<string>().Should().Be(name[^255..]);
    }

    [Fact]
    public async Task Records_The_File_By_Its_Name_And_Its_Options()
    {
        // Act
        var result = await ParseAsync(Scraping.Page, "a.html", "text/html", """{ "onlyMainContent": false }""", 200);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Parse);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
        record.Target.Should().Be("a.html");
        record.Host.Should().BeNull();
        record.Fetch.Should().BeNull();
        record.Options.Should().Contain("mainOnly");
    }

    [Theory]
    [InlineData("", 200)]
    [InlineData(""", "mobile": true""", 400)]
    public async Task Given_Zero_Data_Retention_The_Record_Has_Neither_Name_Nor_Options(string option, int status)
    {
        // Arrange
        var name = $"{Scraping.Secret}.html";
        var options = $$"""{ "zeroDataRetention": true, "excludeTags": [".{{Scraping.Secret}}"]{{option}} }""";

        // Act
        var result = await ParseAsync(Scraping.Page, name, "text/html", options, status);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Parse);
        JsonSerializer.Serialize(record).Should().NotContain(Scraping.Secret);
    }

    [Fact]
    public async Task Given_No_Key_The_File_Is_Refused()
    {
        // Arrange
        var form = new MultipartFormDataContent
        {
            { FileOf([65], "text/plain"), "file", "a.txt" }
        };

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.MultipartFormData(form).ToUrl(PostCompatParseEndpoint.Route);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        result.Assert.CompatError("UNAUTHORIZED");
    }
}
