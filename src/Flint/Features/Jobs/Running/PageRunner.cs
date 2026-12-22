using System.Diagnostics;
using Flint.Features.Fetching;
using Flint.Features.Jobs.Requests;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Marten;

namespace Flint.Features.Jobs.Running;

internal sealed class PageRunner(
    RunningPages running, PageSlots slots, JobRequests requests, IScraper scraper, PageFinisher finisher,
    IDocumentStore store, NetworkClock clock)
    : IPageRunner
{
    // On top of the request's own timeout, for a scrape that doesn't keep to it
    private static readonly TimeSpan Margin = TimeSpan.FromSeconds(60);

    public async Task RunAsync(ScrapeJobPage message, CancellationToken cancellationToken)
    {
        using var page = await running.BeginAsync(message, cancellationToken);

        try
        {
            using var slot = await slots.EnterAsync(page.Token);
            await ScrapeAsync(message, page.Token);
        }
        catch (OperationCanceledException) when (page.IsCancelled)
        {
            // Whoever cancelled the job has settled its pages
        }
    }

    // No transaction is open while the page is fetched
    private async Task ScrapeAsync(ScrapeJobPage message, CancellationToken cancellationToken)
    {
        var work = await FindWorkAsync(message, cancellationToken);
        if (work is null) return;

        var outcome = await ScrapeAsync(work, cancellationToken);
        await finisher.FinishAsync(message.JobId, message.PageId, outcome, cancellationToken);
    }

    // Null when the page is done with or the job is over
    private async Task<PageWork?> FindWorkAsync(ScrapeJobPage message, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var page = await session.LoadAsync<JobPage>(message.PageId, cancellationToken);
        var job = await session.LoadAsync<Job>(message.JobId, cancellationToken);
        if (page is not { State: JobPageState.Dispatched } || job is not { Status: JobStatus.Running }) return null;

        return new PageWork(job, page.Url);
    }

    private async Task<PageOutcome> ScrapeAsync(PageWork work, CancellationToken cancellationToken)
    {
        var start = clock.Now;
        using var span = JobsTelemetry.StartPage(work.Url);

        try
        {
            var request = requests
                .OptionsOf(work.Job)
                .For(work.Url);
            var result = await ScrapeAsync(request, work.Caller, cancellationToken);

            return new PageOutcome(result, Error: null, clock.Since(start));
        }
        catch (FlintException exception)
        {
            span?.SetStatus(ActivityStatusCode.Error);
            return new PageOutcome(Result: null, exception.Error, clock.Since(start));
        }
    }

    private async Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var limit = TimeSpan.FromMilliseconds(request.Request.TimeoutMs) + Margin;
        using var deadline = new Deadline(limit, clock, cancellationToken);

        try
        {
            // Without the wait a scrape that ignores its token would hold the page, and with it the job, for good
            return await scraper
                .ScrapeAsync(request, caller, deadline.Token)
                .WaitAsync(deadline.Token);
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
}
