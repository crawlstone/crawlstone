using Flint.Infrastructure.Live;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flint.Tests.Infrastructure.Live;

public class LiveFeedTests : UnitTestBase
{
    private readonly LiveFeed _feed = new(NullLogger<LiveFeed>.Instance);

    private readonly List<LiveUpdate> _seen = [];

    [Fact]
    public void Given_A_Subscriber_It_Hears_Its_Topic_Alone()
    {
        // Arrange
        using var subscription = _feed.Subscribe(LiveTopics.Jobs, _seen.Add);

        // Act
        _feed.Publish(new(LiveTopics.Requests));
        _feed.Publish(new(LiveTopics.Jobs));

        // Assert
        _seen.Should().Equal(new LiveUpdate(LiveTopics.Jobs));
    }

    [Fact]
    public void Given_A_Disposed_Subscription_Nothing_Arrives()
    {
        // Arrange
        var subscription = _feed.Subscribe(LiveTopics.Jobs, _seen.Add);

        // Act
        subscription.Dispose();
        subscription.Dispose();
        _feed.Publish(new(LiveTopics.Jobs));

        // Assert
        _seen.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Subscriber_That_Throws_The_Others_Still_Hear()
    {
        // Arrange
        using var broken = _feed.Subscribe(LiveTopics.Settings, _ => throw new InvalidOperationException());
        using var working = _feed.Subscribe(LiveTopics.Settings, _seen.Add);

        // Act
        _feed.Publish(new(LiveTopics.Settings));

        // Assert
        _seen.Should().ContainSingle();
    }
}
