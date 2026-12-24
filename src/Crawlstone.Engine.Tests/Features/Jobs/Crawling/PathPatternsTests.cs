using System.Text.RegularExpressions;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Crawling;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Jobs.Crawling;

public class PathPatternsTests : UnitTestBase
{
    [Theory]
    [InlineData("/blog/post", "^/blog/", null, true)]
    [InlineData("/shop/post", "^/blog/", null, false)]
    [InlineData("/blog/draft/1", "^/blog/", "/draft/", false)]
    [InlineData("/shop?from=/blog/", "^/blog/", null, false)]
    [InlineData("/%C3%BCber-uns", "^/über", null, true)]
    [InlineData("/%C3%BCber-uns", null, "%C3%BC", false)]
    [InlineData("/any", null, null, true)]
    public void Lets_A_Page_Through_When_No_Exclude_And_Some_Include_Match(
        string path, string? include, string? exclude, bool expected)
    {
        // Arrange
        var patterns = new PathPatterns(Request(include, exclude));

        // Act
        var isAllowed = patterns.Allow(new Uri($"https://shop.example{path}"), TimeOn(new FakeTimeProvider()));

        // Assert
        isAllowed.Should().Be(expected);
    }

    [Fact]
    public void Given_The_Whole_Url_To_Match_Its_Host_And_Query_Count()
    {
        // Arrange
        var request = Request(@"^https://shop\.example/.*[?&]page=\d", exclude: null) with
        {
            MatchFullUrl = true
        };

        var patterns = new PathPatterns(request);

        // Act
        var isAllowed = patterns.Allow(new Uri("https://shop.example/list?page=2"), TimeOn(new FakeTimeProvider()));

        // Assert
        isAllowed.Should().BeTrue();
    }

    [Theory]
    [InlineData("(")]
    [InlineData("")]
    [InlineData("(?=a)b")]
    [InlineData(@"(a)\1")]
    [InlineData("((a{1000}){1000}){1000}")]
    public void Given_A_Pattern_The_Engine_Refuses_It_Has_A_Problem(string pattern)
    {
        // Act
        var problem = PathPatterns.ProblemOf(pattern);

        // Assert
        problem.Should().NotBeNull();
    }

    [Fact]
    public void Given_A_Pattern_That_Explodes_With_Backtracking_It_Is_Fast()
    {
        // Arrange
        var patterns = new PathPatterns(Request("^(/|a+)+$", exclude: null));
        var url = new Uri($"https://shop.example/{new string('a', 2_000)}!");

        // Act
        var isAllowed = patterns.Allow(url, TimeOn(TimeProvider.System));

        // Assert
        isAllowed.Should().BeFalse();
    }

    [Fact]
    public void Given_Patterns_That_Take_Too_Long_Together_It_Gives_Up()
    {
        // Arrange
        var page = new Uri("https://shop.example/a");
        var patterns = new PathPatterns(Request("a", exclude: null));
        var time = TimeOf(TimeSpan.FromSeconds(6));
        patterns.Allow(page, time);

        // Act
        var next = () => patterns.Allow(page, time);

        // Assert
        next.Should().Throw<RegexMatchTimeoutException>();
    }

    [Fact]
    public void Given_So_Many_Addresses_That_Harmless_Patterns_Take_Long_It_Does_Not_Give_Up()
    {
        // Arrange
        var page = new Uri("https://shop.example/a");
        var patterns = new PathPatterns(Request("a", exclude: null));
        var time = TimeOf(TimeSpan.FromMilliseconds(0.5));

        // Act
        var all = () => Enumerable.Range(0, 100_000).All(_ => patterns.Allow(page, time));

        // Assert
        all().Should().BeTrue();
    }

    // Each match seems to take as long
    private static MatchTime TimeOf(TimeSpan match) =>
        TimeOn(new FakeTimeProvider
        {
            AutoAdvanceAmount = match
        });

    private static MatchTime TimeOn(TimeProvider time) => new(new NetworkClock(time));

    private static CrawlRequest Request(string? include, string? exclude) =>
        new()
        {
            Url = new Uri("https://shop.example/"),
            IncludePaths = include is null ? [] : [include],
            ExcludePaths = exclude is null ? [] : [exclude]
        };
}
