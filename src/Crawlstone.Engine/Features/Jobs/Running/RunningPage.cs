namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>A page under way here; its token ends with the message's and with a cancel of the job.</summary>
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

    public CancellationToken Token => _stopping.Token;

    public Task Ended => _ended.Task;

    // The job's cancel, not the message's end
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
