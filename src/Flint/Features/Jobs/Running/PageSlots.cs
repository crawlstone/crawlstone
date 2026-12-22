using Microsoft.Extensions.Options;

namespace Flint.Features.Jobs.Running;

/// <summary>Bounds the pages of all jobs that are scraped at once on this instance: `Jobs:Workers`.</summary>
public sealed class PageSlots : IDisposable
{
    private readonly Lock _changing = new();

    // The longest waiting first; whoever is in it has neither a slot nor been cancelled
    private readonly LinkedList<TaskCompletionSource> _waiting = [];

    private readonly IDisposable? _listening;

    private int _workers;

    private int _running;

    public PageSlots(IOptionsMonitor<JobsOptions> options)
    {
        _workers = options.CurrentValue.Workers;
        _listening = options.OnChange(Apply);
    }

    /// <summary>Waits for a slot, the longest waiting first, and holds it until the result is disposed.</summary>
    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Continuations run elsewhere, so no caller's code runs under the lock
        var turn = new LinkedListNode<TaskCompletionSource>(new(TaskCreationOptions.RunContinuationsAsynchronously));

        lock (_changing)
        {
            _waiting.AddLast(turn);
            Admit();
        }

        await using var cancelling = cancellationToken.Register(() => Withdraw(turn, cancellationToken));
        await turn.Value.Task;

        return new Slot(this);
    }

    // Who has a slot by now keeps it; who is still in the queue leaves it
    private void Withdraw(LinkedListNode<TaskCompletionSource> turn, CancellationToken cancellationToken)
    {
        lock (_changing)
        {
            if (turn.List is null) return;

            _waiting.Remove(turn);
        }

        turn.Value.TrySetCanceled(cancellationToken);
    }

    private void Apply(JobsOptions options)
    {
        lock (_changing)
        {
            _workers = options.Workers;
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
        while (_running < _workers && _waiting.First is { } next)
        {
            _waiting.RemoveFirst();
            _running++;
            next.Value.SetResult();
        }
    }

    public void Dispose() => _listening?.Dispose();

    private sealed class Slot(PageSlots slots) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) slots.Release();
        }
    }
}
