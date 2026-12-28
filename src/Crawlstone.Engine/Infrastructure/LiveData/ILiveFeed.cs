namespace Crawlstone.Engine.Infrastructure.LiveData;

/// <summary>
/// Tells the open pages of this instance what changed.
/// </summary>
public interface ILiveFeed
{
    /// <summary>
    /// Calls <paramref name="handler"/> for every update of the topic until the result is disposed.
    /// It starts on the publisher's thread, which doesn't wait for it; a failure of its task is logged.
    /// </summary>
    IDisposable Subscribe(string topic, Func<LiveUpdate, Task> handler);

    /// <summary>
    /// Hands the update to its topic's subscribers, never throwing for one of theirs.
    /// </summary>
    void Publish(LiveUpdate update);

    /// <summary>
    /// Logs the failure of work on a topic that nobody waits for.
    /// </summary>
    void Watch(string topic, Task work);
}
