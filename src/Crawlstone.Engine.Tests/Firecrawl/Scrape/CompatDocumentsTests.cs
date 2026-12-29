using System.Text.Json;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Firecrawl.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Scrape;

public class CompatDocumentsTests : UnitTestBase
{
    private CompatTestData Compat => Data.Of<CompatTestData>();

    private BlobLink File => new($"/files/{Compat.Token}", DateTimeOffset.UnixEpoch);

    private string FileUrl => $"https://crawlstone.example:8443/files/{Compat.Token}";

    [Fact]
    public void Given_A_Screenshot_It_Is_Linked_At_The_Callers_Address()
    {
        // Act
        var document = DocumentOf(Compat.Result with { Screenshot = File });

        // Assert
        document.Screenshot.Should().Be(FileUrl);
    }

    [Fact]
    public void Given_Outputs_Of_Actions_They_Have_Firecrawls_Names()
    {
        // Arrange
        var outputs = new ActionOutputs
        {
            Pdfs = [File],
            Screenshots = [File],
            Scripts = [new ScriptResult("string", JsonSerializer.SerializeToElement("Zirbe"))],
            Scrapes = [new PageScrape(Compat.Result.Url, "<p>Zirbe</p>")],
            Outcomes = [new ActionOutcome(0, "type", ActionStatus.Applied, TimeSpan.Zero, null)]
        };

        // Act
        var document = DocumentOf(Compat.Result with { Actions = outputs });

        // Assert
        document.Actions!.Pdfs.Should().Equal(FileUrl);
        document.Actions.Screenshots.Should().Equal(FileUrl);
        document.Actions.Scrapes.Should().Equal(outputs.Scrapes);
        document.Actions.JavascriptReturns.Should().Equal(outputs.Scripts);
        document.Actions.Outcomes.Should().Equal(outputs.Outcomes[0] with { Type = "write" });
    }

    [Theory]
    [InlineData(FetchRung.Http, "basic")]
    [InlineData(FetchRung.Browser, "basic")]
    [InlineData(FetchRung.ProxyHttp, "stealth")]
    [InlineData(FetchRung.ProxyBrowser, "stealth")]
    public void Given_A_Rung_The_Proxy_Has_Firecrawls_Name(FetchRung rung, string proxy)
    {
        // Arrange
        var fetch = Compat.Result.Fetch with { Rung = rung };

        // Act
        var document = DocumentOf(Compat.Result with { Fetch = fetch });

        // Assert
        document.Metadata["proxyUsed"].Should().Be(proxy);
    }

    [Theory]
    [InlineData(404, "Not Found")]
    [InlineData(599, "HTTP 599")]
    public void Given_An_Error_Page_The_Metadata_Name_The_Error(int status, string error)
    {
        // Act
        var document = DocumentOf(Compat.Result with { StatusCode = status });

        // Assert
        document.Metadata["error"].Should().Be(error);
        document.Metadata["statusCode"].Should().Be(status);
    }

    [Fact]
    public void Given_A_Format_That_Timed_Out_The_Metadata_Call_The_Page_Partial()
    {
        // Act
        var whole = DocumentOf(Compat.Result);
        var partial = DocumentOf(Compat.Result with { TimedOutFormats = ["json"] });

        // Assert
        whole.Metadata.Should().NotContainKeys("partial", "timedOutFormats");
        partial.Metadata["partial"].Should().Be(true);
        partial.Metadata["timedOutFormats"].Should().BeEquivalentTo(new[] { "json" });
    }

    [Fact]
    public void Given_A_Part_Of_A_Pdf_The_Metadata_Tell_How_Much_Was_Read()
    {
        // Arrange
        var pdf = new PageMetadata { PageCount = 3, PagesRead = 2 };

        // Act
        var document = DocumentOf(Compat.Result with { Metadata = pdf });

        // Assert
        document.Metadata["numPages"].Should().Be(2);
        document.Metadata["totalPages"].Should().Be(3);
    }

    [Theory]
    [InlineData("proxy_used")]
    [InlineData("cache_state")]
    [InlineData("num_pages")]
    [InlineData("concurrency_limited")]
    [InlineData("ProxyUsed")]
    public void Given_A_Tag_Named_As_The_Python_Sdk_Names_A_Field_It_Is_Left_Out(string name)
    {
        // Arrange
        var tags = new Dictionary<string, IReadOnlyList<string>> { [name] = ["evil"] };

        // Act
        var document = DocumentOf(Compat.Result with { Metadata = new PageMetadata { Meta = tags } });

        // Assert
        document.Metadata.Values.Should().NotContain("evil");
    }

    [Theory]
    [InlineData("text/html; charset=utf-8", "html-conversion")]
    [InlineData("text/markdown", "markdown-direct")]
    [InlineData("application/pdf", null)]
    public void Given_Markdown_The_Metadata_Tell_Where_It_Is_From(string contentType, string? source)
    {
        // Act
        var document = DocumentOf(Compat.Result with { Markdown = "Zirbe", ContentType = contentType });

        // Assert
        document.Metadata.GetValueOrDefault("markdownSource").Should().Be(source);
    }

    [Fact]
    public void Given_No_Result_The_Document_Has_The_Address_Alone()
    {
        // Act
        var document = CompatDocuments.WithoutResult("https://shop.example/a");

        // Assert
        document.Metadata.Should().ContainSingle();
        document.Metadata["sourceURL"].Should().Be("https://shop.example/a");
        document.Markdown.Should().BeNull();
    }

    private static CompatDocument DocumentOf(ScrapeResult result) =>
        new CompatDocuments("https://crawlstone.example:8443").Of(result, result.Url.OriginalString, []);
}
