using Flint.Features.Fetching;
using Flint.Features.Jobs;
using Flint.Features.Jobs.Crawling;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Features.Jobs.Crawling;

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
    public void Given_Too_Many_Crawls_At_Once_The_One_Without_A_Page_For_The_Longest_Is_Forgotten()
    {
        // Arrange
        var oldest = _patterns.Of(_job, Request);
        var others = Enumerable
            .Range(1, 16)
            .Select(number => Guid.CreateVersion7(DateTimeOffset.UnixEpoch.AddSeconds(number)))
            .ToList();

        // Act
        foreach (var other in others)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
            _patterns.Of(other, Request);
        }

        var again = _patterns.Of(_job, Request);

        // Assert
        again.Should().NotBeSameAs(oldest);
    }

    public void Dispose() => _patterns.Dispose();
}
