using Crawlstone.Engine.Features.ApiKeys;

namespace Crawlstone.Engine.Tests.Features.ApiKeys;

public class RequestBucketTests : UnitTestBase
{
    private static readonly TimeSpan Now = TimeSpan.FromHours(1);

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(300)]
    [InlineData(100_000)]
    public void Given_A_Full_Bucket_A_Minutes_Requests_Pass_At_Once_And_No_More(int perMinute)
    {
        // Arrange
        var bucket = new RequestBucket(perMinute);

        // Act
        var waits = Enumerable
            .Range(0, perMinute + 1)
            .Select(_ => bucket.Take(Now))
            .ToList();

        // Assert
        waits.SkipLast(1).Should().OnlyContain(wait => wait == TimeSpan.Zero);
        waits[^1].Should().BeGreaterThan(TimeSpan.Zero);
    }

    [Fact]
    public void Given_An_Empty_Bucket_The_Wait_It_Names_Is_Enough_For_One_Request()
    {
        // Arrange
        var bucket = new RequestBucket(perMinute: 7);
        for (var taken = 0; taken < 7; taken++)
        {
            bucket.Take(Now);
        }

        var wait = bucket.Take(Now);

        // Act
        var first = bucket.Take(Now + wait);
        var second = bucket.Take(Now + wait);

        // Assert
        first.Should().Be(TimeSpan.Zero);
        second.Should().Be(TimeSpan.FromMinutes(1) / 7);
    }

    [Fact]
    public void Given_Refused_Requests_The_Wait_Grows_No_Longer()
    {
        // Arrange
        var bucket = new RequestBucket(perMinute: 1);
        bucket.Take(Now);

        // Act
        var first = bucket.Take(Now);
        var second = bucket.Take(Now);

        // Assert
        second.Should().Be(first);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(20, 2)]
    [InlineData(39, 2)]
    [InlineData(40, 3)]
    [InlineData(600, 3)]
    public void Given_Two_Of_Three_Taken_It_Refills_Evenly(int seconds, int remaining)
    {
        // Arrange
        var bucket = new RequestBucket(perMinute: 3);
        bucket.Take(Now);
        bucket.Take(Now);

        // Act
        var left = bucket.RemainingAt(Now + TimeSpan.FromSeconds(seconds));

        // Assert
        left.Should().Be(remaining);
    }
}
