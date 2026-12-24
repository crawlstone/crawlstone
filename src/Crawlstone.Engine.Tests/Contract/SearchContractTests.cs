using Firecrawl.Exceptions;
using Firecrawl.Models;
using Crawlstone.Engine.Tests.Contract.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Contract;

public class SearchContractTests(ContractFixture fixture) : ContractTestBase(fixture)
{
    [Fact]
    public async Task Given_No_Options_The_Web_Hits_Come_With_Their_Positions()
    {
        // Arrange
        var query = Scraping.Text;
        Fixture.SearchFinds(
            query,
            new { url = "https://a.test/1", title = "Zirbe", content = "Holz" },
            new { url = "https://a.test/2", title = "Lärche" });
        var client = await ClientAsync();

        // Act
        var found = await client.SearchAsync(query, cancellationToken: Ct);

        // Assert
        found.Web.Should().HaveCount(2);
        found.Web![0].Url.Should().Be("https://a.test/1");
        found.Web[0].Title.Should().Be("Zirbe");
        found.Web[0].Description.Should().Be("Holz");
        found.Web[0].Position.Should().Be(1);
        found.Web[0].Markdown.Should().BeNull();
        found.Web[1].Description.Should().BeNull();
        found.News.Should().BeNullOrEmpty();
        found.Images.Should().BeNullOrEmpty();
    }

    [Fact]
    public async Task Given_Every_Source_Each_Has_Its_Shape()
    {
        // Arrange
        var query = Scraping.Text;
        Fixture.SearchFinds(query, new
        {
            url = "https://a.test/n",
            title = "Zirbe",
            content = "Holz",
            img_src = "https://a.test/a.jpg",
            publishedDate = "2026-11-01",
            resolution = "1500×1000"
        });
        var client = await ClientAsync();
        var options = new SearchOptions
        {
            Sources = ["web", "news", "images"]
        };

        // Act
        var found = await client.SearchAsync(query, options, Ct);

        // Assert
        found.Web.Should().ContainSingle();
        found.News.Should().ContainSingle();
        found.News![0].Snippet.Should().Be("Holz");
        found.News[0].Date.Should().Be("2026-11-01T00:00:00");
        found.News[0].ImageUrl.Should().Be("https://a.test/a.jpg");
        found.News[0].Position.Should().Be(1);
        found.Images.Should().ContainSingle();
        found.Images![0].ImageUrl.Should().Be("https://a.test/a.jpg");
        found.Images[0].Url.Should().Be("https://a.test/n");
        found.Images[0].ImageWidth.Should().Be(1500);
        found.Images[0].ImageHeight.Should().Be(1000);
    }

    [Fact]
    public async Task Given_Every_Option_The_Sdk_Sends_It_Is_Taken()
    {
        // Arrange
        var query = Scraping.Text;
        var client = await ClientAsync();
        var options = new SearchOptions
        {
            Sources = [new Dictionary<string, object> { ["type"] = "web" }],
            Categories = ["github"],
            Limit = 3,
            Tbs = "sbd:1,qdr:w",
            Location = "Vienna,Austria",
            Country = "AT",
            IgnoreInvalidURLs = true,
            Timeout = 20_000,
            Integration = "crawlstone-tests",
            ScrapeOptions = new ScrapeOptions
            {
                Formats = ["markdown"]
            }
        };
        Fixture.SearchFinds($"{query} site:github.com", new { url = "https://github.com/a", title = "Zirbe" });

        // Act
        var found = await client.SearchAsync(query, options, Ct);

        // Assert
        found.Web.Should().ContainSingle();
        found.Web![0].Category.Should().Be("github");
    }

    [Fact]
    public async Task Given_Scrape_Options_The_Hits_Carry_Documents_And_A_Failing_One_Stays()
    {
        // Arrange
        var query = Scraping.Text;
        var site = Site();
        Fixture.SearchFinds(
            query,
            new { url = "http://169.254.169.254/latest/", title = "Blocked" },
            new { url = site.Url("/").AbsoluteUri, title = "Zirbe" });
        var client = await ClientAsync();
        var options = new SearchOptions
        {
            ScrapeOptions = new ScrapeOptions
            {
                Formats = ["markdown", "links"]
            }
        };

        // Act
        var found = await client.SearchAsync(query, options, Ct);

        // Assert
        found.Web.Should().HaveCount(2);
        found.Web![0].Title.Should().Be("Blocked");
        found.Web[0].Markdown.Should().BeNull();
        found.Web[1].Markdown.Should().Contain(Scraping.Text);
        found.Web[1].Links.Should().Equal(site.Url("/next").AbsoluteUri);
        $"{found.Web[1].Metadata!["statusCode"]}".Should().Be("200");
    }

    [Fact]
    public async Task Given_A_Source_Crawlstone_Does_Not_Have_The_Sdk_Throws_Once()
    {
        // Arrange
        var client = await ClientAsync();
        var options = new SearchOptions
        {
            Sources = ["papers"]
        };

        // Act
        var failure = await Record.ExceptionAsync(() => client.SearchAsync(Scraping.Text, options, Ct));

        // Assert
        failure.Assert.Failed<FirecrawlException>(400, "INVALID_REQUEST");
        failure!.Message.Should().Contain("`papers`");
        Calls.Attempts.Should().Be(1);
    }
}
