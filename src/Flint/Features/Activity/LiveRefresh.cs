using Flint.Infrastructure.Live;

namespace Flint.Features.Activity;

/// <summary>
/// Calls `refresh` after updates of the topics, at most once per interval however many come: a busy instance sends a
/// page no more than a quiet one.
/// </summary>
internal sealed class LiveRefresh : IDisposable
{
    private readonly TimeProvider _time;

    private readonly TimeSpan _interval;

    private readonly Func<Task> _refresh;

    private readonly CancellationTokenSource _stopped = new();

    private readonly List<IDisposable> _subscriptions;

    private int _isDue;

    public LiveRefresh(
        ILiveFeed feed, TimeProvider time, TimeSpan interval, Func<Task> refresh, params string[] topics)
    {
        _time = time;
        _interval = interval;
        _refresh = refresh;
        _subscriptions = [.. topics.Select(topic => feed.Subscribe(topic, OnUpdateAsync))];
    }

    private async Task OnUpdateAsync(LiveUpdate update)
    {
        if (Interlocked.Exchange(ref _isDue, 1) != 0) return;

        try
        {
            await Task.Delay(_interval, _time, _stopped.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        // Before the work, so an update that comes during it gets a turn of its own
        Interlocked.Exchange(ref _isDue, 0);
        await _refresh();
    }

    public void Dispose()
    {
        _subscriptions.ForEach(subscription => subscription.Dispose());
        _stopped.Cancel();
    }
}
