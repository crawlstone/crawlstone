using Flint.Features.Fetching;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Jobs.Running;

/// <summary>One scrape of a page, and whether another one could run its actions a second time.</summary>
internal sealed class PageAttempt(IScraper scraper, NetworkClock clock, ScrapeRequest request, Caller caller)
{
    // On top of the request's own timeout, for a scrape that doesn't keep to it
    private static readonly TimeSpan Margin = TimeSpan.FromSeconds(60);

    private static readonly TimeSpan LongestEnd = TimeSpan.FromSeconds(2);

    private readonly ActionProgress _progress = new();

    private Task _scrape = Task.CompletedTask;

    public bool HasActions => request.Browser.Actions.Count > 0;

    public async Task<ScrapeResult> RunAsync(CancellationToken cancellationToken)
    {
        var limit = TimeSpan.FromMilliseconds(request.Request.TimeoutMs) + Margin;
        using var deadline = new Deadline(limit, clock, cancellationToken);

        try
        {
            var scrape = scraper.ScrapeAsync(request, caller, _progress, steps: null, deadline.Token);
            _scrape = scrape;

            // Without the wait a scrape that ignores its token would hold the page, and with it the job, for good
            return await scrape.WaitAsync(deadline.Token);
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            throw new FlintException(new FlintError(ErrorCode.Timeout, "The page didn't come to an end."));
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Nobody asked for it, and a cancelled message comes back without end
            throw new InvalidOperationException("The scrape cancelled itself.", exception);
        }
    }

    /// <summary>Asked once the scrape failed; one that is still under way then may yet begin them.</summary>
    public async Task<bool> MayHaveActedAsync()
    {
        if (!HasActions) return false;

        await Task.WhenAny(_scrape, Task.Delay(LongestEnd, clock.Provider));

        return _progress.HasBegun || !_scrape.IsCompleted;
    }
}
