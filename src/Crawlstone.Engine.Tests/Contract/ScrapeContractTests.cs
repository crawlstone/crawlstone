using System.Text.Json;
using Crawlstone.Engine.Tests.Contract.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Firecrawl.Models;

namespace Crawlstone.Engine.Tests.Contract;

public class ScrapeContractTests(ContractFixture fixture) : ContractTestBase(fixture)
{
    [Fact]
    public async Task Given_No_Options_The_Document_Is_Markdown()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();

        // Act
        var document = await client.ScrapeAsync(site.Url("/").AbsoluteUri, cancellationToken: Ct);

        // Assert
        document.Markdown.Should().Contain(Scraping.Text);
        document.Html.Should().BeNull();
        document.Links.Should().BeNull();
        document.Warning.Should().BeNull();
    }

    [Fact]
    public async Task Given_Every_Format_Each_Property_Is_Filled()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            Formats = ["markdown", "html", "rawHtml", "links", "images"]
        };

        // Act
        var document = await client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct);

        // Assert
        document.Markdown.Should().Contain(Scraping.Text);
        document.Html.Should().Contain(Scraping.Text);
        document.RawHtml.Should().Be(Scraping.Page);
        document.Links.Should().Equal(site.Url("/next").AbsoluteUri);
        document.Images.Should().Equal(site.Url("/a.png").AbsoluteUri);
    }

    [Fact]
    public async Task Describes_The_Page_In_The_Metadata()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();

        // Act
        var document = await client.ScrapeAsync(site.Url("/").AbsoluteUri, cancellationToken: Ct);

        // Assert
        var metadata = document.Metadata!.ToDictionary(entry => entry.Key, entry => $"{entry.Value}");
        metadata["title"].Should().Be(Scraping.Title);
        metadata["statusCode"].Should().Be("200");
        metadata["sourceURL"].Should().Be(site.Url("/").AbsoluteUri);
        metadata["url"].Should().Be(site.Url("/").AbsoluteUri);
    }

    [Fact]
    public async Task Given_An_Error_Page_Of_The_Site_The_Sdk_Returns_It()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Page, 404));
        var client = await ClientAsync();

        // Act
        var document = await client.ScrapeAsync(site.Url("/").AbsoluteUri, cancellationToken: Ct);

        // Assert
        $"{document.Metadata!["statusCode"]}".Should().Be("404");
    }

    [Fact]
    public async Task Given_Headers_And_Languages_The_Site_Receives_Them()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            Headers = new() { ["X-Campaign"] = Scraping.Text },
            Location = new LocationConfig { Country = "AT", Languages = ["de-AT"] }
        };

        // Act
        await client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct);

        // Assert
        var visit = site.Requests.Single(request => request.Path == "/");
        visit.Header("X-Campaign").Should().Be(Scraping.Text);
        visit.Header("Accept-Language").Should().StartWith("de-AT");
    }

    [Fact]
    public async Task Given_Tags_Only_Those_Are_Kept()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            OnlyMainContent = false,
            IncludeTags = ["main"],
            ExcludeTags = ["h1"]
        };

        // Act
        var document = await client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct);

        // Assert
        document.Markdown.Should().Contain(Scraping.Text);
        document.Markdown.Should().NotContain(Scraping.Title);
    }

    [Theory]
    [InlineData(null, true, 1)]
    [InlineData(0L, true, 2)]
    [InlineData(null, false, 2)]
    public async Task Given_Cache_Options_The_Site_Is_Visited_As_Asked(long? maxAge, bool stores, int visits)
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            MaxAge = maxAge,
            StoreInCache = stores
        };

        // Act
        await client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct);
        await client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct);

        // Assert
        site.Paths.Count(path => path == "/").Should().Be(visits);
    }

    [Fact]
    public async Task Given_An_Untrusted_Certificate_It_Is_Skipped_When_Asked()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            SkipTlsVerification = true
        };

        // Act
        var document = await client.ScrapeAsync(site.SecureUrl("/").AbsoluteUri, options, Ct);

        // Assert
        document.Markdown.Should().Contain(Scraping.Text);
    }

    [Fact]
    public async Task Given_Options_Crawlstone_Lacks_The_Document_Carries_The_Warning()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            Proxy = "stealth",
            Integration = "crm",
            Parsers = [new Dictionary<string, object> { ["type"] = "pdf", ["mode"] = "ocr" }],
            Formats = ["markdown"]
        };

        // Act
        var document = await client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct);

        // Assert
        document.Markdown.Should().Contain(Scraping.Text);
        document.Warning.Should().Contain("`proxy: stealth`");
        document.Warning.Should().Contain("`pdf.mode`");
    }

    [Fact]
    public async Task Given_Json_And_A_Summary_The_Sdk_Reads_What_The_Model_Wrote()
    {
        // Arrange
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            Formats = ["summary", new JsonFormat { Prompt = "Prices", Schema = new() { ["type"] = "object" } }]
        };

        // Act
        var document = await client.ScrapeAsync(Site().Url("/").AbsoluteUri, options, Ct);

        // Assert
        document.Warning.Should().BeNull();
        document.Markdown.Should().BeNull();
        document.Summary.Should().Be(ContractFixture.Summary);
        JsonSerializer.Serialize(document.Json).Should().Be("""{"price":12}""");
    }

    [Fact]
    public async Task Given_A_Screenshot_And_Actions_The_Sdk_Reads_Each_Of_Their_Results()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(ActionPage.Html));
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            Formats = ["markdown", "screenshot"],
            Actions =
            [
                new() { ["type"] = "write", ["selector"] = "#name", ["text"] = "Anna" },
                new() { ["type"] = "click", ["selector"] = "#greet" },
                new() { ["type"] = "wait", ["milliseconds"] = 10 },
                new() { ["type"] = "press", ["key"] = "Tab" },
                new()
                {
                    ["type"] = "scroll",
                    ["direction"] = "down",
                    ["selector"] = "#box",
                    ["amount"] = 120
                },
                new() { ["type"] = "screenshot", ["fullPage"] = true, ["quality"] = 50 },
                new() { ["type"] = "scrape" },
                new() { ["type"] = "executeJavascript", ["script"] = "document.title" },
                new()
                {
                    ["type"] = "executeJavascript",
                    ["script"] = "document.getElementById('box').scrollTop"
                },
                new() { ["type"] = "pdf", ["format"] = "A4", ["landscape"] = true, ["scale"] = 0.5 }
            ]
        };

        // Act
        var document = await client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct);

        // Assert
        document.Markdown.Should().Contain("Hello Anna");
        document.Screenshot.Should().StartWith("http://localhost/files/");
        var results = JsonSerializer.SerializeToNode(document.Actions)!;
        results["screenshots"]!.AsArray().Should().ContainSingle();
        results["screenshots"]![0]!.GetValue<string>().Should().StartWith("http://localhost/files/");
        results["scrapes"]!.AsArray().Should().ContainSingle();
        results["scrapes"]![0]!["url"]!.GetValue<string>().Should().Be(site.Url("/").AbsoluteUri);
        results["scrapes"]![0]!["html"]!.GetValue<string>().Should().Contain("Hello Anna");
        results["javascriptReturns"]!.AsArray().Should().HaveCount(2);
        results["javascriptReturns"]![0]!["type"]!.GetValue<string>().Should().Be("string");
        results["javascriptReturns"]![0]!["value"]!.GetValue<string>().Should().Be("Actions");
        results["javascriptReturns"]![1]!["type"]!.GetValue<string>().Should().Be("number");
        results["javascriptReturns"]![1]!["value"]!.GetValue<int>().Should().Be(120);
        results["pdfs"]!.AsArray().Should().ContainSingle();
        results["pdfs"]![0]!.GetValue<string>().Should().StartWith("http://localhost/files/");
    }
}
