using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Crawling;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Jobs.Crawling;

public sealed class CrawlPatternsTests : UnitTestBase, IDisposable
{
    private static readonly CrawlRequest Request = new()
    {
        Url = new Uri("https://shop.example/"),
        IncludePaths = ["^/a"]
    };

    private readonly Guid _job = Guid.CreateVersion7(DateTimeOffset.UnixEpoch);

    private readonly FakeTimeProvider _time = new();

    private readonly CrawlPatterns _patterns;

    public CrawlPatternsTests() => _patterns = new CrawlPatterns(new NetworkClock(_time));

    [Fact]
    public void Given_Another_Page_Of_A_Crawl_Its_Patterns_Are_Not_Built_Again()
    {
        // Act
        var first = _patterns.Of(_job, Request);
        var second = _patterns.Of(_job, Request);

        // Assert
        second.Should().BeSameAs(first);
    }

    [Fact]
    public void Given_A_Crawl_That_Is_Over_Its_Patterns_Are_Forgotten()
    {
        // Arrange
        var first = _patterns.Of(_job, Request);

        // Act
        _time.Advance(2 * CrawlPatterns.IdleLimit);
        var second = _patterns.Of(_job, Request);

        // Assert
        second.Should().NotBeSameAs(first);
    }

    [Fact]
    public void Given_Too_Many_Patterns_At_Once_The_Crawl_Without_A_Page_For_The_Longest_Is_Forgotten()
    {
        // Arrange
        var half = RequestWith(CrawlPatterns.Most / 2);
        var oldest = _patterns.Of(JobOf(1), half);
        _time.Advance(TimeSpan.FromSeconds(1));
        var newer = _patterns.Of(JobOf(2), half);
        _time.Advance(TimeSpan.FromSeconds(1));

        // Act
        _patterns.Of(JobOf(3), Request);
        var newerAgain = _patterns.Of(JobOf(2), half);
        var oldestAgain = _patterns.Of(JobOf(1), half);

        // Assert
        newerAgain.Should().BeSameAs(newer);
        oldestAgain.Should().NotBeSameAs(oldest);
    }

    [Fact]
    public void Given_Many_Crawls_With_Few_Patterns_All_Of_Them_Are_Kept()
    {
        // Arrange
        var first = _patterns.Of(JobOf(0), Request);

        // Act
        foreach (var number in Enumerable.Range(1, 100))
        {
            _patterns.Of(JobOf(number), Request);
        }

        var again = _patterns.Of(JobOf(0), Request);

        // Assert
        again.Should().BeSameAs(first);
    }

    [Fact]
    public void Given_A_Crawl_Without_Patterns_It_Takes_No_Entry()
    {
        // Arrange
        var plain = RequestWith(0);

        // Act
        var first = _patterns.Of(_job, plain);
        var second = _patterns.Of(_job, plain);

        // Assert
        second.Should().NotBeSameAs(first);
    }

    private static Guid JobOf(int number) => new(number, 0, 0, new byte[8]);

    private static CrawlRequest RequestWith(int patterns) =>
        Request with
        {
            IncludePaths = [.. Enumerable.Range(1, patterns).Select(number => $"^/{number}/")]
        };

    public void Dispose() => _patterns.Dispose();
}
