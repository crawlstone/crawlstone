using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Tests.Infrastructure.LiveData.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Engine.Tests.Infrastructure.LiveData;

public class LiveFeedTests : UnitTestBase
{
    private readonly LiveFeed _feed = new(NullLogger<LiveFeed>.Instance);

    private readonly List<LiveUpdate> _seen = [];

    [Fact]
    public void Given_A_Subscriber_It_Hears_Its_Topic_Alone()
    {
        // Arrange
        using var subscription = _feed.Subscribe(LiveTopics.Jobs, SeeAsync);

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
        var subscription = _feed.Subscribe(LiveTopics.Jobs, SeeAsync);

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
        using var working = _feed.Subscribe(LiveTopics.Settings, SeeAsync);

        // Act
        _feed.Publish(new(LiveTopics.Settings));

        // Assert
        _seen.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Handler_That_Throws_After_An_Await_The_Failure_Is_Logged()
    {
        // Arrange
        var logger = new WarningRecorder<LiveFeed>();
        var feed = new LiveFeed(logger);
        var release = new TaskCompletionSource();
        using var broken = feed.Subscribe(LiveTopics.Jobs, async _ =>
        {
            await release.Task;
            throw new InvalidOperationException();
        });

        // Act
        feed.Publish(new(LiveTopics.Jobs));
        release.SetResult();
        var failure = await logger.Warned.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Assert
        failure.Should().BeOfType<InvalidOperationException>();
    }

    private Task SeeAsync(LiveUpdate update)
    {
        _seen.Add(update);
        return Task.CompletedTask;
    }
}
