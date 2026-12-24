namespace Crawlstone.Engine.Features.Fetching.Politeness;

/// <summary>Who runs at a host and who waits for it, in order. The gate calls every member under its lock.</summary>
internal sealed class HostLine : IDisposable
{
    private readonly NetworkClock _clock;

    private readonly ITimer _timer;

    private readonly LinkedList<HostWaiter> _waiting = [];

    private long _lastUsed;

    private long? _lastStart;

    private long _closedAt;

    private TimeSpan _closedFor;

    private int _running;

    public HostLine(NetworkClock clock, Action<HostLine> wake)
    {
        _clock = clock;
        _lastUsed = clock.Now;
        _timer = clock.Provider.CreateTimer(
            _ => wake(this), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public bool HasIdled(TimeSpan limit) => _running == 0 && _waiting.Count == 0 && _clock.Since(_lastUsed) >= limit;

    public void Join(HostWaiter waiter) => _waiting.AddLast(waiter);

    // False once the waiter was let in, whose slot is then the caller's to give back
    public bool Leave(HostWaiter waiter) => _waiting.Remove(waiter);

    public void Release()
    {
        _running--;
        _lastUsed = _clock.Now;
    }

    public void Close(TimeSpan duration)
    {
        if (duration <= ClosedFor()) return;

        _closedFor = duration;
        _closedAt = _clock.Now;
        _lastUsed = _clock.Now;
    }

    // Lets in everyone whose turn it is and sets the timer for the next one
    public void Advance(int concurrency, Func<HostSlot> createSlot)
    {
        while (_waiting.First is { } first && _running < concurrency)
        {
            var wait = TimeUntilStart(first.Value.Delay);
            if (wait > TimeSpan.Zero)
            {
                WakeIn(wait);
                return;
            }

            _running++;
            _waiting.RemoveFirst();
            _lastStart = _clock.Now;
            first.Value.Entry.SetResult(createSlot());
        }
    }

    private TimeSpan TimeUntilStart(TimeSpan delay)
    {
        var gap = _lastStart is { } last
            ? delay - _clock.Since(last)
            : TimeSpan.Zero;

        var closed = ClosedFor();

        return gap > closed
            ? gap
            : closed;
    }

    private TimeSpan ClosedFor() => _closedFor - _clock.Since(_closedAt);

    // Rounded up, or the timer rings a moment too early
    private void WakeIn(TimeSpan wait) =>
        _timer.Change(TimeSpan.FromMilliseconds(Math.Ceiling(wait.TotalMilliseconds)), Timeout.InfiniteTimeSpan);

    public void Dispose()
    {
        _timer.Dispose();
        foreach (var waiter in _waiting)
        {
            waiter.Entry.TrySetCanceled();
        }

        _waiting.Clear();
    }
}
