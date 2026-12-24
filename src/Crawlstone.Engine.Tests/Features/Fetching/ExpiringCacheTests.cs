using Crawlstone.Engine.Features.Fetching;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Fetching;

public class ExpiringCacheTests : UnitTestBase
{
    private readonly FakeTimeProvider _time = new();

    private readonly ExpiringCache<string> _cache;

    public ExpiringCacheTests() => _cache = new ExpiringCache<string>(2, _time);

    [Fact]
    public void Given_A_Value_Past_Its_Time_It_Is_Gone()
    {
        // Arrange
        Store("a", 10);

        // Act
        _time.Advance(TimeSpan.FromMinutes(10));

        // Assert
        _cache.Find("a").Should().BeNull();
    }

    [Fact]
    public void Given_A_Full_Cache_The_Value_That_Ends_First_Makes_Room()
    {
        // Arrange
        Store("late", 30);
        Store("early", 10);

        // Act
        Store("new", 20);

        // Assert
        _cache.Find("new").Should().Be("new");
        _cache.Find("early").Should().BeNull();
        _cache.Find("late").Should().Be("late");
    }

    [Fact]
    public void Given_A_Key_Stored_Again_Nothing_Else_Leaves()
    {
        // Arrange
        Store("a", 10);
        Store("b", 20);

        // Act
        Store("b", 30);

        // Assert
        _cache.Find("a").Should().Be("a");
        _cache.Find("b").Should().Be("b");
    }

    private void Store(string key, int minutes) =>
        _cache.Store(key, key, _time.GetUtcNow() + TimeSpan.FromMinutes(minutes));
}
