using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.ApiKeys;

/// <summary>
/// Bounds the scrapes callers wait for: <c>Limits:ConcurrentScrapes</c> run, <c>Limits:QueuedScrapes</c> wait.
/// </summary>
public sealed class ScrapeSlots : IDisposable
{
    // Nobody knows when a slot comes free; a direct scrape takes about this long
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);

    private readonly Lock _changing = new();

    // The longest waiting first; whoever is in it has neither a slot nor been cancelled
    private readonly LinkedList<TaskCompletionSource<IDisposable>> _waiting = [];

    private readonly IDisposable? _listening;

    private LimitsOptions _limits;

    private int _running;

    public ScrapeSlots(IOptionsMonitor<LimitsOptions> limits)
    {
        _limits = limits.CurrentValue;
        _listening = limits.OnChange(Apply);
    }

    /// <summary>
    /// Waits for a slot, the longest waiting first, and holds it until the result is disposed.
    /// The token carries the request's own timeout, so waiting counts against it.
    /// </summary>
    /// <exception cref="CrawlstoneException">The queue is full, <c>rate_limited</c>.</exception>
    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var turn = Join();
        using var cancelling = cancellationToken.Register(() => Withdraw(turn, cancellationToken));

        return await turn.Value.Task;
    }

    // A turn of its own, with a slot at once while one is free
    private LinkedListNode<TaskCompletionSource<IDisposable>> Join()
    {
        // Continuations run elsewhere, so no caller's code runs under the lock
        var turn = new LinkedListNode<TaskCompletionSource<IDisposable>>(
            new(TaskCreationOptions.RunContinuationsAsynchronously));

        lock (_changing)
        {
            _waiting.AddLast(turn);
            Admit();

            if (turn.List is not null && _waiting.Count > _limits.QueuedScrapes)
            {
                _waiting.Remove(turn);
                throw QueueIsFull();
            }
        }

        return turn;
    }

    // Who has a slot by now keeps it; who is still in the queue leaves it
    private void Withdraw(
        LinkedListNode<TaskCompletionSource<IDisposable>> turn, CancellationToken cancellationToken)
    {
        lock (_changing)
        {
            if (turn.List is null) return;

            _waiting.Remove(turn);
        }

        turn.Value.TrySetCanceled(cancellationToken);
    }

    // The gate stays the same one, so who runs and who waits count against the new limits
    private void Apply(LimitsOptions limits)
    {
        lock (_changing)
        {
            _limits = limits;
            Admit();
        }
    }

    private void Release()
    {
        lock (_changing)
        {
            _running--;
            Admit();
        }
    }

    // Under the lock
    private void Admit()
    {
        while (_running < _limits.ConcurrentScrapes && _waiting.First is { } next)
        {
            _waiting.RemoveFirst();
            _running++;
            next.Value.SetResult(new Slot(this));
        }
    }

    private static CrawlstoneException QueueIsFull() =>
        new(new CrawlstoneError(ErrorCode.RateLimited, "Too many scrapes are waiting already. Try again in a moment.")
        {
            RetryAfter = RetryAfter
        });

    public void Dispose() => _listening?.Dispose();

    private sealed class Slot(ScrapeSlots slots) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) slots.Release();
        }
    }
}
