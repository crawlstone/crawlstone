using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// Bounds the visits to slow hosts to half of the workers. Each keeps its worker through the gaps of its host, where a
/// page redirects for example, and as many slow hosts as workers would leave none to the other jobs.
/// </summary>
internal sealed class SlowShare : IDisposable
{
    private readonly Lock _changing = new();

    // The longest waiting first
    private readonly LinkedList<TaskCompletionSource> _waiting = [];

    private readonly IDisposable? _listening;

    private int _most;

    private int _held;

    public SlowShare(IOptionsMonitor<JobsOptions> options)
    {
        _most = HalfOf(options.CurrentValue);
        _listening = options.OnChange(Apply);
    }

    /// <summary>How many visits have a place.</summary>
    public int Held
    {
        get
        {
            lock (_changing)
            {
                return _held;
            }
        }
    }

    /// <summary>Waits for a place, and holds it until the result is disposed.</summary>
    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var entry = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        lock (_changing)
        {
            _waiting.AddLast(entry);
            Admit();
        }

        await using var cancelling = cancellationToken.Register(() => Withdraw(entry, cancellationToken));
        await entry.Task;

        return new Place(this);
    }

    private void Withdraw(TaskCompletionSource entry, CancellationToken cancellationToken)
    {
        lock (_changing)
        {
            // Who has a place by now keeps it
            if (!_waiting.Remove(entry)) return;
        }

        entry.TrySetCanceled(cancellationToken);
    }

    private void Apply(JobsOptions options)
    {
        lock (_changing)
        {
            _most = HalfOf(options);
            Admit();
        }
    }

    private void Release()
    {
        lock (_changing)
        {
            _held--;
            Admit();
        }
    }

    // Under the lock
    private void Admit()
    {
        while (_held < _most && _waiting.First is { } next)
        {
            _waiting.RemoveFirst();
            _held++;
            next.Value.SetResult();
        }
    }

    // A single worker has to do for all
    private static int HalfOf(JobsOptions options) => Math.Max(1, options.Workers / 2);

    public void Dispose() => _listening?.Dispose();

    private sealed class Place(SlowShare share) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) share.Release();
        }
    }
}
