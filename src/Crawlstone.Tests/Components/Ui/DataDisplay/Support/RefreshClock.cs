using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

// Says when a live refresh waits out its interval, so a test moves the clock no sooner
public sealed class RefreshClock : FakeTimeProvider
{
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    private readonly SemaphoreSlim _waits = new(0);

    public Task<bool> WaitingAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        _waits.WaitAsync(timeout, cancellationToken);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        if (dueTime == Interval) _waits.Release();

        return timer;
    }
}
