namespace Flint.Infrastructure.Live;

/// <summary>
/// Calls `refresh` after updates of the topics, at most once per interval however many come: a busy instance sends a
/// page no more than a quiet one.
/// </summary>
public sealed class LiveRefresh : IDisposable
{
    private readonly TimeProvider _time;

    private readonly TimeSpan _interval;

    private readonly Func<CancellationToken, Task> _refresh;

    private readonly CancellationTokenSource _stopped = new();

    private readonly List<IDisposable> _subscriptions;

    private int _isDue;

    public LiveRefresh(
        ILiveFeed feed, TimeProvider time, TimeSpan interval, Func<CancellationToken, Task> refresh,
        params string[] topics)
    {
        _time = time;
        _interval = interval;
        _refresh = refresh;
        _subscriptions = [.. topics.Select(topic => feed.Subscribe(topic, _ => RequestAsync()))];
    }

    /// <summary>Asks for a refresh as an update does, for one the page couldn't make use of when it came.</summary>
    public async Task RequestAsync()
    {
        if (Interlocked.Exchange(ref _isDue, 1) != 0) return;

        try
        {
            await Task.Delay(_interval, _time, _stopped.Token);

            // Before the work, so an update that comes during it gets a turn of its own
            Interlocked.Exchange(ref _isDue, 0);
            await _refresh(_stopped.Token);
        }
        catch (Exception) when (_stopped.IsCancellationRequested)
        {
            // The page is gone, and nobody waits for its refresh
        }
    }

    public void Dispose()
    {
        _subscriptions.ForEach(subscription => subscription.Dispose());
        _stopped.Cancel();
    }
}
