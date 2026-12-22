using System.Diagnostics.CodeAnalysis;
using Flint.Features.Fetching;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Playground.Runs;

/// <summary>
/// The last run of one tab: under way, or with its result, its failure or that it was cancelled. It belongs to the
/// page's circuit, whose `invoke` it uses for what arrives from other threads.
/// </summary>
public sealed partial class PlaygroundRun<TResult>(
    Func<Action, Task> invoke, Action changed, TimeProvider time, ILogger logger) : IDisposable
    where TResult : class
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    private Attempt? _current;

    private bool _disposed;

    public TResult? Result { get; private set; }

    public Exception? Failure { get; private set; }

    public bool IsCancelled { get; private set; }

    public TimeSpan Duration { get; private set; }

    [MemberNotNullWhen(true, nameof(_current))]
    public bool IsRunning => _current is not null;

    /// <summary>How the page is being fetched, as long as that is known.</summary>
    public FetchRung? Rung => _current?.Rung;

    public TimeSpan Elapsed =>
        _current is { } current
            ? time.GetElapsedTime(current.Start)
            : Duration;

    /// <summary>Starts the work and returns when it ended; while another run is under way it does nothing.</summary>
    public async Task StartAsync(Func<Action<FetchRung>, CancellationToken, Task<TResult>> work)
    {
        if (IsRunning || _disposed) return;

        var attempt = Begin();
        using var ticking = time.CreateTimer(_ => Post(attempt, changed), state: null, Tick, Tick);

        try
        {
            var result = await work(
                rung => Post(attempt, () => Follow(attempt, rung)), attempt.Cancelling.Token);

            if (End(attempt)) Result = result;
        }
        catch (Exception exception)
        {
            if (End(attempt)) Fail(exception);
        }

        if (!_disposed) changed();
    }

    /// <summary>Shows the run as cancelled at once; the work behind it may take a moment to stop.</summary>
    public void Cancel()
    {
        if (_current is not { } attempt || !End(attempt)) return;

        IsCancelled = true;
        Abandon(attempt);
        changed();
    }

    /// <summary>Forgets the last run, and gives up one under way: the page shows another request now.</summary>
    public void Clear()
    {
        if (_current is { } attempt) Abandon(attempt);

        _current = null;
        Result = null;
        Failure = null;
        IsCancelled = false;
    }

    private Attempt Begin()
    {
        Clear();
        _current = new Attempt(time.GetTimestamp());
        changed();

        return _current;
    }

    // False for a run that was cancelled, whose late answer nobody waits for any more
    private bool End(Attempt attempt)
    {
        if (_current != attempt) return false;

        Duration = time.GetElapsedTime(attempt.Start);
        _current = null;

        return true;
    }

    private void Fail(Exception exception)
    {
        Failure = exception;
        if (exception is not FlintException) LogUnexpected(exception);
    }

    private void Follow(Attempt attempt, FetchRung rung)
    {
        attempt.Rung = rung;
        changed();
    }

    // From another thread; the run may be over by the time the circuit gets to it
    private void Post(Attempt attempt, Action action) =>
        _ = invoke(() =>
        {
            if (_current == attempt && !_disposed) action();
        });

    [LoggerMessage(Level = LogLevel.Error, Message = "A run of the playground failed unexpectedly")]
    private partial void LogUnexpected(Exception exception);

    public void Dispose()
    {
        _disposed = true;
        if (_current is { } attempt) Abandon(attempt);
        _current = null;
    }

    // On the pool: what stops there, a browser page for example, must not hold up the circuit
    private static void Abandon(Attempt attempt) => _ = attempt.Cancelling.CancelAsync();

    private sealed class Attempt(long start)
    {
        public long Start { get; } = start;

        public CancellationTokenSource Cancelling { get; } = new();

        public FetchRung? Rung { get; set; }
    }
}
