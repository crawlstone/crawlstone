namespace Crawlstone.Engine.Features.Fetching.Browsing;

// For as long as it lasts, the page doesn't leave by itself for another site
internal sealed class PageHold : IDisposable
{
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _used = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Ended => _ended.Task;

    // Completes once it holds the page: Chrome then answers no call, so await this along with any call in a hold
    public Task Used => _used.Task;

    // Whether the work came to its end before the page wanted to leave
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
