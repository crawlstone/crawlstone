using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Jobs.Crawls;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Tests.Jobs.Crawls;

public class CrawlScopeTests : UnitTestBase
{
    [Theory]
    [InlineData("https://docs.example.com/guide/start", true)]
    [InlineData("https://docs.example.com/guide/a/b", true)]
    [InlineData("http://www.docs.example.com/guide/a", true)]
    [InlineData("https://docs.example.com/", false)]
    [InlineData("https://docs.example.com/guidebook", false)]
    [InlineData("https://docs.example.com:8443/guide/a", false)]
    [InlineData("https://example.com/guide/a", false)]
    [InlineData("https://other.example/guide/a", false)]
    public void Takes_What_Lies_Below_The_Folder_Of_The_Start(string url, bool expected)
    {
        // Act
        var isTaken = Takes(Request(), url);

        // Assert
        isTaken.Should().Be(expected);
    }

    [Theory]
    [InlineData("https://docs.example.com/", true)]
    [InlineData("https://example.com/", false)]
    public void Given_The_Entire_Domain_It_Takes_Every_Path_Of_The_Host(string url, bool expected)
    {
        // Act
        var isTaken = Takes(Request() with { EntireDomain = true }, url);

        // Assert
        isTaken.Should().Be(expected);
    }

    [Theory]
    [InlineData("https://example.com/", true)]
    [InlineData("https://a.b.example.com/any", true)]
    [InlineData("https://docs.example.com/", false)]
    [InlineData("https://example.com.evil.example/", false)]
    [InlineData("https://notexample.com/", false)]
    public void Given_Subdomains_It_Takes_The_Hosts_Of_The_Domain(string url, bool expected)
    {
        // Act
        var isTaken = Takes(Request() with { Subdomains = true }, url);

        // Assert
        isTaken.Should().Be(expected);
    }

    [Fact]
    public void Given_Subdomains_Of_A_Shared_Host_It_Stays_With_Its_Owner()
    {
        // Arrange
        var request = Request() with
        {
            Url = new Uri("https://anna.github.io/"),
            Subdomains = true
        };

        // Act
        var isTaken = Takes(request, "https://lukas.github.io/");

        // Assert
        isTaken.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://other.example/a", true)]
    [InlineData("https://docs.example.com/", false)]
    public void Given_External_Links_It_Takes_Other_Hosts_But_No_More_Of_Its_Own(string url, bool expected)
    {
        // Act
        var isTaken = Takes(Request() with { ExternalLinks = true }, url);

        // Assert
        isTaken.Should().Be(expected);
    }

    [Theory]
    [InlineData("/a%2fb/start", "/a%2fb/c")]
    [InlineData("/app;jsessionid=1A2B/start", "/app/b")]
    public void Given_Another_Spelling_Of_The_Folder_It_Takes_What_Lies_Below(string start, string link)
    {
        // Arrange
        var url = new Uri(Request().Url, start);
        var page = PageAddress.Of(new Uri(url, link));

        // Act
        var isBelowStart = ScopeOf(Request() with { Url = url }, landedAt: null).Takes(page);
        var isBelowLanding = ScopeOf(Request(), landedAt: url).Takes(page);

        // Assert
        isBelowStart.Should().BeTrue();
        isBelowLanding.Should().BeTrue();
    }

    [Fact]
    public void Given_A_Start_That_Led_Elsewhere_It_Covers_Both_Places()
    {
        // Arrange
        var scope = ScopeOf(Request(), new Uri("https://help.example.org/en/"));

        // Act
        var here = scope.Takes(new Uri("https://docs.example.com/guide/a"));
        var there = scope.Takes(new Uri("https://help.example.org/en/a"));
        var beside = scope.Takes(new Uri("https://help.example.org/de/a"));

        // Assert
        here.Should().BeTrue();
        there.Should().BeTrue();
        beside.Should().BeFalse();
    }

    private static bool Takes(CrawlRequest request, string url) => ScopeOf(request, landedAt: null).Takes(new Uri(url));

    private static CrawlScope ScopeOf(CrawlRequest request, Uri? landedAt) =>
        new(
            request, JobFacade.Native, landedAt, new PathPatterns(request),
            new MatchTime(new NetworkClock(TimeProvider.System)));

    private static CrawlRequest Request() =>
        new()
        {
            Url = new Uri("https://docs.example.com/guide/start")
        };
}
