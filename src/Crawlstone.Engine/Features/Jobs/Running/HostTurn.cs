using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// The turn at one host, which one page has at a time, the longest waiting first. It is free again a gap after the last
/// one ended, since a page may ask the host up to its end.
/// </summary>
internal sealed class HostTurn(NetworkClock clock)
{
    // A timer counts in whole ones
    private static readonly TimeSpan TimerStep = TimeSpan.FromMilliseconds(1);

    private readonly SemaphoreSlim _free = new(1);

    private long _lastUsed = clock.Now;

    // Only who has the turn reads or writes it
    private long? _lastEnd;

    public bool HasIdled(TimeSpan limit) =>
        _free.CurrentCount > 0 && clock.Since(Interlocked.Read(ref _lastUsed)) >= limit;

    public void Touch() => Interlocked.Exchange(ref _lastUsed, clock.Now);

    /// <summary>Waits for the turn, and holds it until the result is disposed.</summary>
    public async Task<Held> TakeAsync(TimeSpan gap, CancellationToken cancellationToken)
    {
        await _free.WaitAsync(cancellationToken);

        try
        {
            await RestAsync(gap, cancellationToken);
        }
        catch
        {
            _free.Release();
            throw;
        }

        return new Held(this);
    }

    private async Task RestAsync(TimeSpan gap, CancellationToken cancellationToken)
    {
        if (_lastEnd is not { } end) return;

        // More than once, since a timer can ring some milliseconds early
        for (var rest = gap - clock.Since(end); rest > TimeSpan.Zero; rest = gap - clock.Since(end))
        {
            await Task.Delay(rest + TimerStep, clock.Provider, cancellationToken);
        }
    }

    private void GiveBack(bool isUsed)
    {
        Touch();
        if (isUsed) _lastEnd = clock.Now;
        _free.Release();
    }

    internal sealed class Held(HostTurn turn) : IDisposable
    {
        private int _isGivenBack;

        public void Dispose() => GiveBack(isUsed: true);

        /// <summary>For a page that asked the host for nothing: the next one doesn't wait a gap for it.</summary>
        public void ReturnUnused() => GiveBack(isUsed: false);

        private void GiveBack(bool isUsed)
        {
            if (Interlocked.Exchange(ref _isGivenBack, 1) == 0) turn.GiveBack(isUsed);
        }
    }
}
