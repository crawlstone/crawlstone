using System.Diagnostics;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Jobs.Crawls;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Marten;

namespace Crawlstone.Engine.Jobs.Runs;

internal sealed class PageRunner(
    RunningPages running, HostPace pace, Visits visits, PageActions actions, JobRequests requests, IScraper scraper,
    IPageExtractors extractors, CrawlExplorer explorer, PageFinisher finisher, IDocumentStore store, NetworkClock clock,
    ShutdownSignal shutdown)
    : IPageRunner
{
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
            await FinishAsync(work, PageOutcome.EndsCrawlstone, cancellationToken);
            return true;
        }

        ScrapeRequest request;

        try
        {
            request = requests.RequestOf(work.Job, work.Page.Url);
        }
        catch (CrawlstoneException exception)
        {
            // The key to the job's request is lost, and its pages must end all the same
            await FinishAsync(work, new PageOutcome(Result: null, exception.Error, TimeSpan.Zero), cancellationToken);
            return true;
        }

        if (work.Page.MayHaveActed)
        {
            await FinishAsync(work, PageOutcome.MayHaveActed, cancellationToken);
            return true;
        }

        var models = new ModelFormats(await extractors.GetAsync(work.Caller, cancellationToken));
        work = work with
        {
            AsksModel = models.AskModel(request.Formats),
            ModelOwner = models.Owner
        };

        if (!mayWait && await HasToWaitAsync(work, request, cancellationToken)) return false;

        // A stopping host begins no page any more; the message comes back after the next start
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown.Stopping);
        await RestAsync(work, waiting.Token);
        await VisitAsync(work, request, cancellationToken);
        return true;
    }

    // For its host, its job or a language model, and longer than the pages ahead of it take
    private async Task<bool> HasToWaitAsync(
        PageWork work, ScrapeRequest request, CancellationToken cancellationToken) =>
        RestOf(work) > TimeSpan.Zero
        || work.AsksModel
        || (!request.Cache.IsAlone && await pace.IsSlowAsync(request.Url, request.Request, cancellationToken));

    private async Task VisitAsync(PageWork work, ScrapeRequest request, CancellationToken cancellationToken)
    {
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown.Stopping);
        await using var visit = await EnterAsync(work, request, waiting.Token);
        var attempt = new PageAttempt(scraper, clock, request, work.Caller, visit, shutdown.Stopping);

        // Another instance has begun with them, and finishes the page
        if (attempt.HasActions && !await actions.TryClaimAsync(work.Page.Id, cancellationToken)) return;

        PageOutcome outcome;

        try
        {
            outcome = await ScrapeAsync(work, attempt, cancellationToken);
        }
        catch (PagePostponedException)
        {
            visit.LeaveHostUnused();
            throw;
        }

        // Before the sitemaps, which take their time: should Crawlstone end over them, the page can begin again
        if (attempt.HasActions && !await attempt.MayHaveActedAsync()) outcome = await ReleaseAsync(work, outcome);

        // Each sitemap of the start is a visit of its own, and may wait long for it
        if (work.IsStart) await visit.DisposeAsync();
        else visit.LeaveHost();

        if (work.Job.Kind is JobKind.Crawl && outcome.EndsJobBy is null)
            outcome = await explorer.ExploreAsync(work, outcome, cancellationToken);

        await FinishAsync(work, outcome, cancellationToken);
        visit.Settle();
    }

    private Task<Visit> EnterAsync(PageWork work, ScrapeRequest request, CancellationToken cancellationToken)
    {
        var transport = request.Request;
        var url = request.Cache.IsAlone
            ? null
            : request.Url;

        return work.AsksModel
            ? visits.EnterForModelAsync(work, url, transport, work.IsSuspect, cancellationToken)
            : visits.EnterAsync(work, url, transport, work.IsSuspect, cancellationToken);
    }

    private async Task<PageOutcome> ReleaseAsync(PageWork work, PageOutcome outcome)
    {
        var isReleased = await actions.ReleaseAsync(work.Page.Id);

        return outcome with
        {
            IsReleased = isReleased
        };
    }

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
        PageWork work, PageAttempt attempt, CancellationToken cancellationToken)
    {
        // Only the scrape: what it brought is saved all the same
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, shutdown.GraceOver);
        var start = clock.Now;
        using var span = JobsTelemetry.StartPage(work.Page.Url);

        try
        {
            var result = await attempt.RunAsync(ending.Token);

            return new PageOutcome(result, Error: null, clock.Since(start));
        }
        catch (CrawlstoneException exception) when (exception is not PagePostponedException)
        {
            span?.SetStatus(ActivityStatusCode.Error);
            return new PageOutcome(Result: null, exception.Error, clock.Since(start))
            {
                IsLast = await attempt.MayHaveActedAsync(),
                EndsJobBy = (exception as JobRefusedException)?.By
            };
        }
        catch when (attempt.HasActions)
        {
            if (!await attempt.MayHaveActedAsync()) await actions.ReleaseAsync(work.Page.Id);
            throw;
        }
    }
}
