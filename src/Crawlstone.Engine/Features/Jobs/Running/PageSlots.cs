using Crawlstone.Engine.Features.Fetching;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// Bounds the pages of all jobs that are scraped at once on this instance: `Jobs:Workers`. A page that may have ended
/// Crawlstone has them all for itself, so that no other counts with it when it does so again.
/// </summary>
internal sealed class PageSlots : IDisposable
{
    /// <summary>
    /// What the other pages give one that runs alone, once until they have ended and once for itself. After it they go
    /// on beside it, since it may take minutes or hang.
    /// </summary>
    public static readonly TimeSpan LongestAlone = TimeSpan.FromSeconds(30);

    // A timer counts in whole ones
    private static readonly TimeSpan TimerStep = TimeSpan.FromMilliseconds(1);

    private readonly Lock _changing = new();

    // The longest waiting first; whoever is in it has neither a slot nor been cancelled
    private readonly LinkedList<Waiter> _waiting = [];

    // Two of those that run alone never run together, however long one takes, and the others get in between
    private readonly SemaphoreSlim _alone = new(1);

    private readonly NetworkClock _clock;

    private readonly ITimer _timer;

    private readonly IDisposable? _listening;

    private Phase _phase;

    private long _phaseStart;

    private int _workers;

    private int _running;

    public PageSlots(IOptionsMonitor<JobsOptions> options, NetworkClock clock)
    {
        _clock = clock;
        _timer = clock.Provider.CreateTimer(_ => EndPhase(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _workers = options.CurrentValue.Workers;
        _listening = options.OnChange(Apply);
    }

    // Of the one page that runs alone, or is about to
    private enum Phase
    {
        None,

        // The others end, and no other starts
        Clearing,

        // They took too long, so it starts beside them
        Joining,

        Alone,

        // It takes too long, so the others start beside it
        Joined
    }

    /// <summary>How many pages have a slot.</summary>
    public int Running
    {
        get
        {
            lock (_changing)
            {
                return _running;
            }
        }
    }

    /// <summary>Waits for a slot, the longest waiting first, and holds it until the result is disposed.</summary>
    public Task<IDisposable> EnterAsync(CancellationToken cancellationToken) =>
        EnterAsync(isAlone: false, cancellationToken);

    /// <summary>
    /// Waits until no other page wants to run alone, which can take long and keeps nobody out. Hold it until the slot
    /// is given back.
    /// </summary>
    public async Task<IDisposable> ReserveAloneAsync(CancellationToken cancellationToken)
    {
        await _alone.WaitAsync(cancellationToken);

        return new Reservation(_alone);
    }

    /// <summary>
    /// Waits until no other page runs and keeps them out, both for a while at most. Only with a reservation.
    /// </summary>
    public Task<IDisposable> EnterAloneAsync(CancellationToken cancellationToken) =>
        EnterAsync(isAlone: true, cancellationToken);

    private async Task<IDisposable> EnterAsync(bool isAlone, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var turn = new LinkedListNode<Waiter>(new Waiter(isAlone));

        lock (_changing)
        {
            _waiting.AddLast(turn);
            Admit();
        }

        await using var cancelling = cancellationToken.Register(() => Withdraw(turn, cancellationToken));
        await turn.Value.Entry.Task;

        return new Slot(this, isAlone);
    }

    // Who has a slot by now keeps it; who is still in the queue leaves it
    private void Withdraw(LinkedListNode<Waiter> turn, CancellationToken cancellationToken)
    {
        lock (_changing)
        {
            if (turn.List is null) return;

            _waiting.Remove(turn);
            if (turn.Value.IsAlone) Begin(Phase.None);
            Admit();
        }

        turn.Value.Entry.TrySetCanceled(cancellationToken);
    }

    private void Apply(JobsOptions options)
    {
        lock (_changing)
        {
            _workers = options.Workers;
            Admit();
        }
    }

    private void Release(bool isAlone)
    {
        lock (_changing)
        {
            _running--;
            if (isAlone) Begin(Phase.None);
            Admit();
        }
    }

    private void EndPhase()
    {
        lock (_changing)
        {
            if (_phase is not (Phase.Clearing or Phase.Alone)) return;

            // It can ring early, or still for the phase before
            var rest = LongestAlone - _clock.Since(_phaseStart);
            if (rest > TimeSpan.Zero)
            {
                _timer.Change(rest + TimerStep, Timeout.InfiniteTimeSpan);
                return;
            }

            _phase = _phase is Phase.Clearing
                ? Phase.Joining
                : Phase.Joined;

            Admit();
        }
    }

    // Under the lock, like all below
    private void Admit()
    {
        while (_waiting.First is { } next)
        {
            if (next.Value.IsAlone && _phase is Phase.None) Begin(Phase.Clearing);
            if (!CanStart(next.Value)) return;

            _waiting.RemoveFirst();
            _running++;
            if (next.Value.IsAlone) Begin(Phase.Alone);
            next.Value.Entry.SetResult();
        }
    }

    private bool CanStart(Waiter next) =>
        next.IsAlone
            ? _running == 0 || (_phase is Phase.Joining && _running < _workers)
            : _phase is not Phase.Alone && _running < _workers;

    private void Begin(Phase phase)
    {
        _phase = phase;
        _phaseStart = _clock.Now;
        var limit = phase is Phase.None
            ? Timeout.InfiniteTimeSpan
            : LongestAlone;

        _timer.Change(limit, Timeout.InfiniteTimeSpan);
    }

    public void Dispose()
    {
        _listening?.Dispose();
        _timer.Dispose();
    }

    private sealed class Waiter(bool isAlone)
    {
        public bool IsAlone { get; } = isAlone;

        // Continues elsewhere, so no caller's code runs under the lock
        public TaskCompletionSource Entry { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class Reservation(SemaphoreSlim alone) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) alone.Release();
        }
    }

    private sealed class Slot(PageSlots slots, bool isAlone) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) slots.Release(isAlone);
        }
    }
}
