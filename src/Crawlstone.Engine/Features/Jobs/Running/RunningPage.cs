namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// A page under way on this instance.
/// </summary>
public sealed class RunningPage(RunningPages all, ScrapeJobPage message, CancellationToken cancellationToken)
    : IDisposable
{
    private readonly Lock _changing = new();

    private readonly CancellationTokenSource _stopping =
        CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private bool _disposed;

    public Guid JobId { get; } = message.JobId;

    public Guid PageId { get; } = message.PageId;

    /// <summary>
    /// Ends with the message's token and with a cancel of the job.
    /// </summary>
    public CancellationToken Token => _stopping.Token;

    public Task Ended => _ended.Task;

    /// <summary>
    /// Whether a cancel of the job stopped the page, not the end of its message.
    /// </summary>
    public bool IsCancelled { get; private set; }

    public void Cancel()
    {
        lock (_changing)
        {
            if (_disposed) return;

            IsCancelled = true;
        }

        // Whoever stops for it needs a moment, and the caller cancels other pages too
        _ = CancelAsync();
    }

    private async Task CancelAsync()
    {
        try
        {
            await _stopping.CancelAsync();
        }
        catch (ObjectDisposedException)
        {
            // It ended by itself in between
        }
    }

    public void Dispose()
    {
        lock (_changing)
        {
            if (_disposed) return;

            _disposed = true;
        }

        all.Remove(this);
        _ended.SetResult();
        _stopping.Dispose();
    }
}
