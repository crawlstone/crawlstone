namespace Flint.Infrastructure.Live;

/// <summary>Tells the open pages of this instance what changed.</summary>
public interface ILiveFeed
{
    /// <summary>
    /// Calls `handler` for every update of the topic until the result is disposed. It runs on the publisher's thread,
    /// so it only notes the change and returns.
    /// </summary>
    IDisposable Subscribe(string topic, Action<LiveUpdate> handler);

    /// <summary>Hands the update to its topic's subscribers, never throwing for one of theirs.</summary>
    void Publish(LiveUpdate update);
}
