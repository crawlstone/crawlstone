using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Tests.Scrape.Requests;

public class FetchMappingTests : UnitTestBase
{
    [Theory]
    [InlineData(false, BrowserMode.Auto, 0, BrowserMode.Never)]
    [InlineData(false, BrowserMode.Always, 0, BrowserMode.Always)]
    [InlineData(false, BrowserMode.Auto, 500, BrowserMode.Auto)]
    [InlineData(true, BrowserMode.Auto, 0, BrowserMode.Auto)]
    public void Given_Raw_Base64_Alone_No_Browser_Changes_The_Page(
        bool hasMarkdown, BrowserMode asked, int wait, BrowserMode expected)
    {
        // Arrange
        FormatRequest[] formats = hasMarkdown
            ? [new RawBase64Format(), new MarkdownFormat()]
            : [new RawBase64Format()];
        var request = new ScrapeRequest
        {
            Url = new Uri("https://shop.example"),
            Formats = formats,
            Browser = new BrowserOptions { Mode = asked, WaitForMs = wait }
        };

        // Act
        var fetch = request.FetchWithin(Timeouts.Fetch);

        // Assert
        fetch.Needs.Mode.Should().Be(expected);
        request.FetchMode.Should().Be(expected);
    }
}
