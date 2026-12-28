using System.Collections.Immutable;

namespace Crawlstone.Engine.Infrastructure.LiveData;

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
            Watch(update.Topic, () => subscriber.Handler(update));
        }
    }

    public void Watch(string topic, Task work) => Watch(topic, () => work);

    private ImmutableList<Subscription> SubscribersOf(string topic) => _topics.GetValueOrDefault(topic, []);

    private void Watch(string topic, Func<Task> work) => _ = LogFailureAsync(topic, work);

    // Takes the task's failure too: an `async void` handler's throw on a dead circuit would end the process
    private async Task LogFailureAsync(string topic, Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception exception)
        {
            // One broken page must not keep the others, or the publisher, from their work
            logger.LogWarning(exception, "A subscriber of {Topic} failed", topic);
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
