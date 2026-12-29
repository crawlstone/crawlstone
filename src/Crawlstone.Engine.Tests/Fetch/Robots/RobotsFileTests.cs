using Crawlstone.Engine.Fetch.Robots;

namespace Crawlstone.Engine.Tests.Fetch.Robots;

public class RobotsFileTests : UnitTestBase
{
    private const string Agent = "CrawlstoneBot";

    [Theory]
    [InlineData("Allow: /a/b\nDisallow: /a", "/a/b/c", true)]
    [InlineData("Allow: /a/b\nDisallow: /a", "/a/c", false)]
    [InlineData("Disallow: /page\nAllow: /page", "/page", true)]
    [InlineData("Disallow: /", "/robots.txt", true)]
    [InlineData("Disallow:", "/anything", true)]
    [InlineData("Disallow: /fish", "/fish.html", false)]
    [InlineData("Disallow: /fish", "/Fish", true)]
    [InlineData("Disallow: /fish/", "/fish", true)]
    [InlineData("Disallow: /*.php", "/folder/file.php?x=1", false)]
    [InlineData("Disallow: /*.php$", "/file.php", false)]
    [InlineData("Disallow: /*.php$", "/file.php?x=1", true)]
    [InlineData("Disallow: /*.php$", "/file.php/x.php", false)]
    [InlineData("Disallow: /a*b*c", "/a-b", true)]
    [InlineData("Disallow: /a*b*c", "/a-b-c-d", false)]
    [InlineData("Disallow: /x$", "/x", false)]
    [InlineData("Disallow: /x$", "/xx", true)]
    [InlineData("Disallow: /*ab*ab$", "/ab", true)]
    [InlineData("Disallow: *secret", "/a/secret", false)]
    [InlineData("Disallow: /*?sort=", "/list?sort=up", false)]
    [InlineData("Disallow: /caf\u00e9", "/caf%C3%A9", false)]
    [InlineData("Disallow: /caf%c3%a9", "/caf\u00e9", false)]
    [InlineData("Disallow: /%7Ejoe", "/~joe", false)]
    [InlineData("Disallow: /~joe", "/%7ejoe", false)]
    [InlineData("Disallow: /a%2Fb", "/a/b", true)]
    [InlineData("Disallow: /a%2fb", "/a%2Fb", false)]
    [InlineData("Disallow: /price%24", "/price$", false)]
    [InlineData("Disallow: /price%24", "/price", true)]
    public void Given_A_Rule_It_Decides_As_The_Rfc_Says(string rules, string path, bool allowed)
    {
        // Arrange
        var file = RobotsFile.Parse($"User-agent: *\n{rules}", Agent);

        // Act
        var allows = file.Allows(Url(path));

        // Assert
        allows.Should().Be(allowed);
    }

    [Theory]
    [InlineData("User-agent: *\nDisallow: /\n\nUser-agent: CrawlstoneBot\nDisallow: /b", "/a", true)]
    [InlineData(
        "User-agent: CrawlstoneBot\nDisallow: /a\n\nUser-agent: x\nDisallow: /b\n" +
        "User-agent: crawlstonebot\nDisallow: /c",
        "/c", false)]
    [InlineData(
        "User-agent: CrawlstoneBot\nDisallow: /a\n\nUser-agent: x\nDisallow: /b\n" +
        "User-agent: crawlstonebot\nDisallow: /c",
        "/b", true)]
    [InlineData("User-agent: x\nUser-agent: CrawlstoneBot\nDisallow: /a", "/a", false)]
    [InlineData("User-agent: CrawlstoneBot/2.0\nDisallow: /a", "/a", false)]
    [InlineData("User-agent: CrawlstoneBotNews\nDisallow: /a", "/a", true)]
    [InlineData("User-agent: *\nDisallow: /\n\nUser-agent: CrawlstoneBot", "/a", true)]
    [InlineData(
        "User-agent: x\nSitemap: https://a.example/s.xml\nUser-agent: CrawlstoneBot\nDisallow: /a", "/a", false)]
    [InlineData("Disallow: /a\nUser-agent: *\nDisallow: /b", "/a", true)]
    public void Given_Several_Groups_The_Agents_Own_Decide(string content, string path, bool allowed)
    {
        // Arrange
        var file = RobotsFile.Parse(content, Agent);

        // Act
        var allows = file.Allows(Url(path));

        // Assert
        allows.Should().Be(allowed);
    }

    [Theory]
    [InlineData("\uFEFFUser-agent: *\r\nDisallow: /a\r\n")]
    [InlineData("user-AGENT : *  # everyone\r DISALLOW:/a # all of it")]
    [InlineData("<html>\nnonsense\nUser-agent: *\nNoindex: /\nDisallow: /a")]
    public void Given_An_Untidy_File_Its_Rules_Are_Read(string content)
    {
        // Act
        var file = RobotsFile.Parse(content, Agent);

        // Assert
        file.Allows(Url("/a")).Should().BeFalse();
        file.Allows(Url("/b")).Should().BeTrue();
    }

    [Theory]
    [InlineData("User-agent: *\nCrawl-delay: 2.5", 2.5)]
    [InlineData("User-agent: *\nCrawl-delay: 86400", 30)]
    [InlineData("User-agent: *\nCrawl-delay: -1", 0)]
    [InlineData("User-agent: *\nCrawl-delay: soon", 0)]
    [InlineData("User-agent: *\nCrawl-delay: NaN", 0)]
    [InlineData("User-agent: *\nCrawl-delay: -Infinity", 0)]
    [InlineData("User-agent: *\nCrawl-delay: 9\n\nUser-agent: CrawlstoneBot\nCrawl-delay: 1", 1)]
    public void Given_A_Crawl_Delay_It_Is_Read_Up_To_Half_A_Minute(string content, double seconds)
    {
        // Act
        var file = RobotsFile.Parse(content, Agent);

        // Assert
        file.CrawlDelay.Should().Be(TimeSpan.FromSeconds(seconds));
    }

    [Fact]
    public void Given_Sitemaps_In_Any_Place_They_Are_All_Listed()
    {
        // Arrange
        const string content = "Sitemap: https://a.example/1\nUser-agent: x\nDisallow: /\nsitemap: https://a.example/2";

        // Act
        var file = RobotsFile.Parse(content, Agent);

        // Assert
        file.Sitemaps.Should().Equal("https://a.example/1", "https://a.example/2");
    }

    private static Uri Url(string path) => new($"https://robots.example{path}");
}
