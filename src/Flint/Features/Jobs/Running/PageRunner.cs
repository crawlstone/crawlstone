using System.Diagnostics;
using Flint.Features.Fetching;
using Flint.Features.Jobs.Crawling;
using Flint.Features.Jobs.Requests;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Marten;

namespace Flint.Features.Jobs.Running;

internal sealed class PageRunner(
    RunningPages running, HostPace pace, PageSlots slots, PageStarts starts, JobRequests requests, IScraper scraper,
    CrawlExplorer explorer, PageFinisher finisher, IDocumentStore store, NetworkClock clock)
    : IPageRunner
{
    // On top of the request's own timeout, for a scrape that doesn't keep to it
    private static readonly TimeSpan Margin = TimeSpan.FromSeconds(60);

    public async Task<bool> RunAsync(ScrapeJobPage message, CancellationToken cancellationToken)
    {
        using var page = await running.BeginAsync(message, cancellationToken);

        try
        {
            var work = await FindWorkAsync(message, page.Token);
            return work is null || await RunAsync(work, message.Waits, page.Token);
        }
        catch (OperationCanceledException) when (page.IsCancelled)
        {
            // Whoever cancelled the job has settled its pages
            return true;
        }
    }

    // Null when the page is done with or the job is over
    private async Task<PageWork?> FindWorkAsync(ScrapeJobPage message, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var page = await session.LoadAsync<JobPage>(message.PageId, cancellationToken);
        var job = await session.LoadAsync<Job>(message.JobId, cancellationToken);
        if (page is not { State: JobPageState.Dispatched } || job is not { Status: JobStatus.Running }) return null;

        var progress = await session.LoadAsync<JobProgress>(message.JobId, cancellationToken);

        return new PageWork(job, page, progress!);
    }

    private async Task<bool> RunAsync(PageWork work, bool mayWait, CancellationToken cancellationToken)
    {
        if (work.Page.Starts >= PageStarts.Most)
        {
            await FinishAsync(work, PageOutcome.EndsFlint, cancellationToken);
            return true;
        }

        ScrapeRequest request;

        try
        {
            request = requests.RequestOf(work.Job, work.Page.Url);
        }
        catch (FlintException exception)
        {
            // The key to the job's request is lost, and its pages must end all the same
            await FinishAsync(work, new PageOutcome(Result: null, exception.Error, TimeSpan.Zero), cancellationToken);
            return true;
        }

        if (!mayWait && await HasToWaitAsync(work, request, cancellationToken)) return false;

        await RestAsync(work, cancellationToken);
        await VisitAsync(work, request, cancellationToken);
        return true;
    }

    // For its host or for its job, and longer than the pages ahead of it take
    private async Task<bool> HasToWaitAsync(
        PageWork work, ScrapeRequest request, CancellationToken cancellationToken) =>
        RestOf(work) > TimeSpan.Zero || await pace.IsSlowAsync(request.Url, request.Request, cancellationToken);

    private async Task VisitAsync(PageWork work, ScrapeRequest request, CancellationToken cancellationToken)
    {
        // The turn first, or a few slow hosts would keep every worker
        using var turn = await pace.EnterAsync(request.Url, request.Request, cancellationToken);
        using var slot = await EnterAsync(work, cancellationToken);
        await starts.CountAsync(work.Page.Id, cancellationToken);

        try
        {
            var outcome = await ScrapeAsync(work, request, cancellationToken);

            // The host has nothing to do with the rest
            turn?.Dispose();

            if (work.Job.Kind is JobKind.Crawl) outcome = await explorer.ExploreAsync(work, outcome, cancellationToken);

            await FinishAsync(work, outcome, cancellationToken);
        }
        catch
        {
            await starts.UndoAsync(work.Page.Id);
            throw;
        }
    }

    private Task<IDisposable> EnterAsync(PageWork work, CancellationToken cancellationToken) =>
        work.IsSuspect
            ? slots.EnterAloneAsync(cancellationToken)
            : slots.EnterAsync(cancellationToken);

    // The page before this one has just ended, as a job with a delay works on one at a time
    private async Task RestAsync(PageWork work, CancellationToken cancellationToken)
    {
        var rest = RestOf(work);
        if (rest > TimeSpan.Zero) await Task.Delay(rest, clock.Provider, cancellationToken);
    }

    private static TimeSpan RestOf(PageWork work) =>
        work.IsStart
            ? TimeSpan.Zero
            : JobRequests.DelayOf(work.Job.Request);

    private Task FinishAsync(PageWork work, PageOutcome outcome, CancellationToken cancellationToken) =>
        finisher.FinishAsync(work.Job.Id, work.Page.Id, outcome, cancellationToken);

    // No transaction is open while the page is fetched
    private async Task<PageOutcome> ScrapeAsync(
        PageWork work, ScrapeRequest request, CancellationToken cancellationToken)
    {
        var start = clock.Now;
        using var span = JobsTelemetry.StartPage(work.Page.Url);

        try
        {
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
