using System.Collections.Immutable;

namespace Flint.Infrastructure.Live;

public sealed class LiveFeed(ILogger<LiveFeed> logger) : ILiveFeed
{
    private readonly Lock _changing = new();

    private readonly Dictionary<string, ImmutableList<Subscription>> _topics = new(StringComparer.Ordinal);

    public IDisposable Subscribe(string topic, Func<LiveUpdate, Task> handler)
    {
        var subscription = new Subscription(this, topic, handler);

        lock (_changing)
        {
            _topics[topic] = SubscribersOf(topic).Add(subscription);
        }

        return subscription;
    }

    public void Publish(LiveUpdate update)
    {
        ImmutableList<Subscription> subscribers;
        lock (_changing)
        {
            subscribers = SubscribersOf(update.Topic);
        }

        foreach (var subscriber in subscribers)
        {
            _ = NotifyAsync(subscriber, update);
        }
    }

    private ImmutableList<Subscription> SubscribersOf(string topic) => _topics.GetValueOrDefault(topic, []);

    // Takes the task's failure too: an `async void` handler's throw on a dead circuit would end the process
    private async Task NotifyAsync(Subscription subscriber, LiveUpdate update)
    {
        try
        {
            await subscriber.Handler(update);
        }
        catch (Exception exception)
        {
            // One broken page must not keep the others, or the publisher, from their work
            logger.LogWarning(exception, "A subscriber of {Topic} failed", update.Topic);
        }
    }

    private void Remove(Subscription subscription)
    {
        lock (_changing)
        {
            var remaining = SubscribersOf(subscription.Topic).Remove(subscription);

            if (remaining.IsEmpty)
                _topics.Remove(subscription.Topic);
            else
                _topics[subscription.Topic] = remaining;
        }
    }

    private sealed class Subscription(LiveFeed feed, string topic, Func<LiveUpdate, Task> handler) : IDisposable
    {
        public string Topic { get; } = topic;

        public Func<LiveUpdate, Task> Handler { get; } = handler;

        public void Dispose() => feed.Remove(this);
    }
}
