using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Content.Pipeline;

/// <summary>
/// Bounds what is read at once to <c>Content:ParallelDocuments</c>, since one page can take 1.5 GB.
/// </summary>
public sealed partial class ReadingPlaces : IDisposable
{
    private readonly Lock _changing = new();

    // The longest waiting first; whoever is in it has neither a place nor been cancelled
    private readonly LinkedList<TaskCompletionSource> _waiting = [];

    private readonly TimeProvider _time;

    private readonly ILogger _logger;

    private readonly IDisposable? _listening;

    private int _places;

    private int _taken;

    public ReadingPlaces(IOptionsMonitor<ContentLimitsOptions> limits, TimeProvider time, ILogger logger)
    {
        _time = time;
        _logger = logger;
        _places = limits.CurrentValue.ParallelDocuments;
        _listening = limits.OnChange(Apply);
    }

    /// <summary>
    /// Runs the work once a place is free, and counts the time limit from then.
    /// Work that runs on after its time is over keeps its place until it ends.
    /// </summary>
    public async Task<T> RunAsync<T>(
        Func<CancellationToken, Task<T>> read, TimeSpan timeLimit, CancellationToken cancellationToken)
    {
        await EnterAsync(cancellationToken);

        using var limit = new CancellationTokenSource(timeLimit, _time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        var token = stop.Token;
        var work = Task.Run(() => read(token), token);

        // A library that takes no token goes on after the time is over, and takes the memory it takes
        _ = work.ContinueWith(Leave, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);

        try
        {
            return await work.WaitAsync(token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            if (!work.IsCompleted) LogStillReading();
            cancellationToken.ThrowIfCancellationRequested();

            var message = $"Reading the page took longer than {timeLimit.TotalSeconds:0} seconds.";
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.Timeout, message));
        }
    }

    private async Task EnterAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Continuations run elsewhere, so no caller's code runs under the lock
        var turn = new LinkedListNode<TaskCompletionSource>(
            new(TaskCreationOptions.RunContinuationsAsynchronously));

        lock (_changing)
        {
            _waiting.AddLast(turn);
            Admit();
        }

        await using var cancelling = cancellationToken.Register(() => Withdraw(turn, cancellationToken));
        await turn.Value.Task;
    }

    // Who has a place by now keeps it; who is still waiting goes
    private void Withdraw(LinkedListNode<TaskCompletionSource> turn, CancellationToken cancellationToken)
    {
        lock (_changing)
        {
            if (turn.List is null) return;

            _waiting.Remove(turn);
        }

        turn.Value.TrySetCanceled(cancellationToken);
    }

    // Asks for the exception as well, which nobody else sees once the time is over
    private void Leave(Task work)
    {
        _ = work.Exception;

        lock (_changing)
        {
            _taken--;
            Admit();
        }
    }

    private void Apply(ContentLimitsOptions limits)
    {
        lock (_changing)
        {
            _places = limits.ParallelDocuments;
            Admit();
        }
    }

    // Under the lock
    private void Admit()
    {
        while (_taken < _places && _waiting.First is { } next)
        {
            _waiting.RemoveFirst();
            _taken++;
            next.Value.SetResult();
        }
    }

    public void Dispose() => _listening?.Dispose();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reading a page goes on after its time and keeps its place")]
    private partial void LogStillReading();
}
