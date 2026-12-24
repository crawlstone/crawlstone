using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Live.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Live;

[Trait("Category", "Live")]
public class LivePageTests(PostgresServer server) : LiveTestBase(server)
{
    [Theory(Skip = Off, SkipUnless = nameof(IsLive))]
    [InlineData("https://www.rfc-editor.org/rfc/rfc9309.html", "Robots Exclusion Protocol")]
    [InlineData("https://de.wikipedia.org/wiki/Wien", "Bundeshauptstadt")]
    [InlineData("https://www.postgresql.org/docs/current/sql-select.html", "retrieve rows from a table")]
    [InlineData("https://quotes.toscrape.com/js/", "Albert Einstein")]
    [InlineData("https://httpbin.org/redirect/2", "httpbin.org/get")]
    public async Task Given_A_Public_Page_Its_Text_Comes_Back(string url, string expected)
    {
        // Arrange
        await using var fixture = await StartAsync();

        // Act
        var result = await ScrapeAsync(fixture, url);

        // Assert
        result.StatusCode.Should().Be(200);
        result.Markdown.Should().Contain(expected);
    }

    // The sites of L1 and L2 in ledger/reports/S29A-1.md: a script that writes late, and parts React streams
    [Theory(Skip = Off, SkipUnless = nameof(IsLive))]
    [InlineData("https://bsky.app/")]
    [InlineData("https://www.zalando.at/")]
    public async Task Given_A_Page_That_Fills_Late_It_Does_Not_Come_Back_Empty(string url)
    {
        // Arrange
        await using var fixture = await StartAsync();

        // Act
        var result = await ScrapeAsync(fixture, url);

        // Assert
        result.StatusCode.Should().Be(200);
        result.Markdown.Should().NotBeNullOrWhiteSpace();
    }

    // M2 and M3 in ledger/reports/S29B-1.md: teasers beside the page's text, and a list named after the sidebar next to it
    [Theory(Skip = Off, SkipUnless = nameof(IsLive))]
    [InlineData("https://www.wienerberger.at/", "Seit mehr als 200 Jahren")]
    [InlineData("https://meta.discourse.org/", "Latest Discussions")]
    public async Task Given_A_Homepage_Its_Own_Text_Is_Not_Left_Out(string url, string expected)
    {
        // Arrange
        await using var fixture = await StartAsync();

        // Act
        var result = await ScrapeAsync(fixture, url);

        // Assert
        result.StatusCode.Should().Be(200);
        result.Markdown.Should().Contain(expected);
    }

    // L3 in ledger/reports/S29A.md: Chrome's own viewer opens the file, so no download starts
    [Fact(Skip = Off, SkipUnless = nameof(IsLive))]
    public async Task Given_A_Public_Pdf_The_Browser_Meets_Its_Text_Comes_Back()
    {
        // Arrange
        await using var fixture = await StartAsync();
        var request = new ScrapeRequest
        {
            Url = new Uri("https://arxiv.org/pdf/1810.04805"),
            Browser = new BrowserOptions
            {
                Mode = BrowserMode.Always
            }
        };

        // Act
        var result = await ScrapeAsync(fixture, request);

        // Assert
        result.StatusCode.Should().Be(200);
        result.Markdown.Should().Contain("Bidirectional Transformers");
    }

    private static Task<ScrapeResult> ScrapeAsync(LiveFixture fixture, string url)
    {
        var request = new ScrapeRequest
        {
            Url = new Uri(url)
        };

        return ScrapeAsync(fixture, request);
    }

    private static Task<ScrapeResult> ScrapeAsync(LiveFixture fixture, ScrapeRequest request) =>
        fixture.Host.Services.GetRequiredService<IScraper>().ScrapeAsync(request, Member, Ct);
}
