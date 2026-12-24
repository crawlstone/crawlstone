namespace Crawlstone.Engine.Infrastructure.Live;

/// <summary>
/// Calls `refresh` after updates of the topics, one call at a time with the interval before each, however many updates
/// come: a busy instance asks a page for no more than a quiet one, and a slow answer is never joined by a second
/// question. Updates that come during a call are answered together by the next one. The call's token ends it after
/// <see cref="Limit"/> and when the page is gone. One that fails is asked again on its own, ever later and
/// <see cref="MostRetries"/> times at most: the update it missed may have been the last.
/// </summary>
public sealed class LiveRefresh : IDisposable
{
    /// <summary>How long one refresh may take, so no open page keeps the database busy.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    public const int MostRetries = 20;

    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(30);

    private readonly ILiveFeed _feed;

    private readonly string _topics;

    private readonly TimeProvider _time;

    private readonly TimeSpan _interval;

    private readonly Func<CancellationToken, Task> _refresh;

    private readonly CancellationTokenSource _stopped = new();

    private readonly List<IDisposable> _subscriptions;

    // Set by a failure, stopped by the next refresh that succeeds
    private readonly ITimer _retry;

    // The updates no finished refresh has answered; whoever makes it more than none runs them all
    private int _unanswered;

    // Since the last success or update
    private int _retries;

    public LiveRefresh(
        ILiveFeed feed, TimeProvider time, TimeSpan interval, Func<CancellationToken, Task> refresh,
        params string[] topics)
    {
        _feed = feed;
        _topics = string.Join(", ", topics);
        _time = time;
        _interval = interval;
        _refresh = refresh;
        _retry = time.CreateTimer(_ => Request(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _subscriptions = [.. topics.Select(topic => feed.Subscribe(topic, _ => HearAsync()))];
    }

    private Task HearAsync()
    {
        Volatile.Write(ref _retries, 0);
        return RequestAsync();
    }

    /// <summary>Asks for a refresh as an update does, for one the page couldn't make use of when it came.</summary>
    public async Task RequestAsync()
    {
        if (Interlocked.Increment(ref _unanswered) > 1) return;

        try
        {
            while (await AnswerAsync())
            {
            }
        }
        catch (Exception) when (_stopped.IsCancellationRequested)
        {
            // The page is gone, and nobody waits for its refresh
        }
    }

    /// <summary>As <see cref="RequestAsync"/>, for a caller that waits for nothing: a failure is logged.</summary>
    public void Request() => _feed.Watch(_topics, RequestAsync());

    // True while updates came that this refresh may have missed
    private async Task<bool> AnswerAsync()
    {
        await Task.Delay(_interval, _time, _stopped.Token);
        var answered = Volatile.Read(ref _unanswered);

        try
        {
            await RefreshAsync();
            Volatile.Write(ref _retries, 0);
            _retry.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
        catch
        {
            // Whatever came during the failure still gets its turn, whose own failure needs no second report
            if (Interlocked.Exchange(ref _unanswered, 0) > answered) Request();
            else AskAgainLater();
            throw;
        }

        return Interlocked.Add(ref _unanswered, -answered) > 0;
    }

    private void AskAgainLater()
    {
        var retry = Interlocked.Increment(ref _retries);
        if (retry > MostRetries) return;

        var seconds = Math.Min(Math.Pow(2, retry - 1), LongestWait.TotalSeconds);
        _retry.Change(TimeSpan.FromSeconds(seconds), Timeout.InfiniteTimeSpan);
    }

    private async Task RefreshAsync()
    {
        using var limit = new CancellationTokenSource(Limit, _time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, _stopped.Token);

        try
        {
            await _refresh(either.Token);
        }
        catch (OperationCanceledException) when (limit.IsCancellationRequested)
        {
            throw new TimeoutException($"A live refresh took longer than {Limit.TotalSeconds} seconds.");
        }
    }

    public void Dispose()
    {
        _subscriptions.ForEach(subscription => subscription.Dispose());
        _stopped.Cancel();
        _retry.Dispose();
    }
}
