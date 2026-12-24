namespace Crawlstone.Engine.Features.Fetching;

/// <summary>One limit over everything a fetch does: waits, headers and body of every attempt.</summary>
internal sealed class Deadline : IDisposable
{
    private readonly long _start;

    private readonly TimeSpan _limit;

    private readonly NetworkClock _clock;

    private readonly CancellationToken _caller;

    private readonly CancellationTokenSource _timer;

    private readonly CancellationTokenSource _linked;

    public Deadline(TimeSpan limit, NetworkClock clock, CancellationToken caller)
    {
        _clock = clock;
        _limit = limit;
        _caller = caller;
        _start = clock.Now;
        _timer = new CancellationTokenSource(limit, clock.Provider);
        _linked = CancellationTokenSource.CreateLinkedTokenSource(_timer.Token, caller);
    }

    public CancellationToken Token => _linked.Token;

    // Never less than nothing: on a busy machine the timer fires late, and none can be made from a negative rest
    public TimeSpan Remaining
    {
        get
        {
            var left = _limit - _clock.Since(_start);
            return left > TimeSpan.Zero
                ? left
                : TimeSpan.Zero;
        }
    }

    // A caller that gave up is no timeout, even when both happened
    public bool HasPassed => _timer.IsCancellationRequested && !_caller.IsCancellationRequested;

    public void Dispose()
    {
        _linked.Dispose();
        _timer.Dispose();
    }
}
