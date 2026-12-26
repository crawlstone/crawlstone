using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Jobs.Options;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Jobs.Runs;

// Bounds pages scraped at once (Jobs:Workers); one that may have ended Crawlstone runs alone, to be counted alone
internal sealed class PageSlots : IDisposable
{
    // How long a lone page waits for the others to end, and then how long they wait for it, as it may hang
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

    // How many pages have a slot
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

    // Waits for a slot, the longest waiting first, and holds it until the result is disposed
    public Task<IDisposable> EnterAsync(CancellationToken cancellationToken) =>
        EnterAsync(isAlone: false, cancellationToken);

    // Can take long but keeps nobody out; hold it until the slot is given back
    public async Task<IDisposable> ReserveAloneAsync(CancellationToken cancellationToken)
    {
        await _alone.WaitAsync(cancellationToken);

        return new Reservation(_alone);
    }

    // Only with a reservation; waits for the others and keeps them out, both for LongestAlone at most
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
