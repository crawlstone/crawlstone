using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Tests.Features.Scraping.Support;

// A caller of a scrape that notes how far it has come
public sealed class RecordedSteps : IScrapeSteps
{
    private readonly CancellationTokenSource _stopping = new();

    private readonly TaskCompletionSource _left = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Left => _left.Task;

    public CancellationToken Stopping => _stopping.Token;

    public bool HasBegun { get; private set; }

    public ValueTask LeaveSiteAsync()
    {
        _left.SetResult();
        return ValueTask.CompletedTask;
    }

    public Task StopAsync() => _stopping.CancelAsync();

    public void BeginModel() => HasBegun = true;
}
