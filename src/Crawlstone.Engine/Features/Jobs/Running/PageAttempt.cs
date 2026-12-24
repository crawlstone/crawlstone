using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// One scrape of a page within its visit, and whether another one could run its actions a second time. The visit ends
/// early when only a language model is still to come.
/// </summary>
internal sealed class PageAttempt(
    IScraper scraper, NetworkClock clock, ScrapeRequest request, Caller caller, Visit visit,
    CancellationToken stopping)
    : IScrapeSteps
{
    // On top of the request's own timeout, for a scrape that doesn't keep to it
    private static readonly TimeSpan Margin = TimeSpan.FromSeconds(60);

    private static readonly TimeSpan LongestEnd = TimeSpan.FromSeconds(2);

    private readonly ActionProgress _progress = new();

    private Task _scrape = Task.CompletedTask;

    private CancellationTokenSource? _limit;

    public bool HasActions => request.Browser.Actions.Count > 0;

    public CancellationToken Stopping => stopping;

    private TimeSpan Longest => TimeSpan.FromMilliseconds(request.Request.TimeoutMs) + Margin;

    public async Task<ScrapeResult> RunAsync(CancellationToken cancellationToken)
    {
        using var limit = new CancellationTokenSource(Longest, clock.Provider);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellationToken);
        _limit = limit;

        try
        {
            var scrape = scraper.ScrapeAsync(request, caller, _progress, this, ending.Token);
            _scrape = scrape;

            // Without the wait a scrape that ignores its token would hold the page, and with it the job, for good
            return await scrape.WaitAsync(ending.Token);
        }
        catch (OperationCanceledException exception)
            when (!cancellationToken.IsCancellationRequested
                && (limit.IsCancellationRequested || !stopping.IsCancellationRequested))
        {
            // Else nobody asked for it, and a cancelled message comes back without end
            throw limit.IsCancellationRequested
                ? new CrawlstoneException(new CrawlstoneError(ErrorCode.Timeout, "The page didn't come to an end."))
                : new InvalidOperationException("The scrape cancelled itself.", exception);
        }
    }

    /// <summary>Asked once the scrape failed; one that is still under way then may yet begin them.</summary>
    public async Task<bool> MayHaveActedAsync()
    {
        if (!HasActions) return false;

        await Task.WhenAny(_scrape, Task.Delay(LongestEnd, clock.Provider));

        return _progress.HasBegun || !_scrape.IsCompleted;
    }

    async ValueTask IScrapeSteps.LeaveSiteAsync()
    {
        await visit.LeaveSiteAsync();

        // The model is busy with other pages now, for which this one must not fail
        EndAfter(Timeout.InfiniteTimeSpan);
    }

    void IScrapeSteps.BeginModel()
    {
        visit.LeaveRoom();
        EndAfter(Longest);
    }

#pragma warning disable RS0030 // The source was built with the clock's provider, whose time it goes by
    private void EndAfter(TimeSpan time) => _limit!.CancelAfter(time);
#pragma warning restore RS0030
}
