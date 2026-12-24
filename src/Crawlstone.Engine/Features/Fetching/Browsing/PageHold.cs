namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>For as long as it lasts, the page doesn't leave by itself for another site.</summary>
internal sealed class PageHold : IDisposable
{
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _used = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Ended => _ended.Task;

    /// <summary>
    /// Completes once it keeps the page from leaving. From then until it ends Chrome answers no call to the page, so
    /// whoever waits for one within a hold waits for this too.
    /// </summary>
    public Task Used => _used.Task;

    /// <summary>Whether the work came to its end before the page wanted to leave.</summary>
    public async Task<bool> FinishesAsync(Task work)
    {
        await Task.WhenAny(work, Used);

        if (!work.IsCompleted)
        {
            _ = work.ContinueWith(done => done.Exception, TaskScheduler.Default);
            return false;
        }

        await work;
        return true;
    }

    public void Use() => _used.TrySetResult();

    public void Dispose() => _ended.TrySetResult();
}
