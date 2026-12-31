using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Jobs.Crawls;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Results;
using Marten;

namespace Crawlstone.Engine.Jobs.Runs;

/// <summary>
/// Records what became of a page and lets the job go on, once per page however often it is told.
/// </summary>
public sealed class PageFinisher(JobChanges changes, IBlobStore blobs, TimeProvider time)
{
    private const string ResultType = "application/json";

    private const int MostAttempts = 2;

    // The job decides when its results go; this only cleans up what it left behind
    private static readonly TimeSpan BlobLifetime = TimeSpan.FromDays(400);

    public async Task FinishAsync(Guid jobId, Guid pageId, PageOutcome outcome, CancellationToken cancellationToken)
    {
        await using var session = changes.Open(outcome.EndsJobBy);

        // Before the lock, since megabytes take their time; without a commit the blob was never there
        var blob = await SaveResultAsync(session, outcome.Result, cancellationToken);

        var change = await changes.LockAsync(session, jobId, cancellationToken);
        if (change is null) return;

        var page = await session.LoadAsync<JobPage>(pageId, cancellationToken);
        if (page is not { State: JobPageState.Dispatched }) return;
        if (outcome.IsReleased && page.MayHaveActed) return;

        var frontier = new CrawlFrontier(session, change);
        var job = await session.LoadAsync<Job>(jobId, cancellationToken);

        if (outcome.Omission is null && await frontier.HasAnotherAsync(page, outcome.Findings, cancellationToken))
        {
            outcome = outcome with
            {
                Omission = PageOmission.Duplicate
            };

            await DeleteAsync(session, blob, outcome.Result, cancellationToken);
        }

        Record(change, page, outcome, blob);
        if (WentWithoutActions(job!, page, outcome)) change.CountWithoutActions();
        if (outcome.Findings is { } findings) await frontier.AddAsync(page, findings, cancellationToken);

        if (outcome.EndsJobBy is { } by)
            await changes.CancelAsync(session, change, by, cancellationToken);
        else
            await GoOnAsync(change, job!, page, outcome, cancellationToken);

        await changes.SaveAsync(change, cancellationToken);
    }

    // The site of the page is another one, or the address led to another one before the first action could begin
    private static bool WentWithoutActions(Job job, JobPage page, PageOutcome outcome)
    {
        if (outcome.Omission is not null || outcome.Result is not { } result) return false;

        var hasLeft = !JobRequests.IsMeantFor(result.FinalUrl, page.Url, withSubdomains: false);

        return JobRequests.LeavesActionsOut(job, page.Url) || (outcome.IsReleased && hasLeft);
    }

    private static async Task GoOnAsync(
        JobChange change, Job job, JobPage page, PageOutcome outcome, CancellationToken cancellationToken)
    {
        // Without its start a crawl has nowhere to go, unless a sitemap showed the way
        var isLost = page.IsStartOf(job) && change.Progress is { IsDone: true, Discovered: 1 };
        var failure = outcome.Findings?.Failure ?? (isLost ? outcome.Error?.Message : null);

        if (failure is not null)
            change.Fail(failure);
        else
            await change.AdvanceAsync(JobRequests.ConcurrencyOf(job.Request), cancellationToken);
    }

    private void Record(JobChange change, JobPage page, PageOutcome outcome, string? blob)
    {
        var tried = page with
        {
            DurationMs = (long)outcome.Duration.TotalMilliseconds,
            FetchedAt = time.GetUtcNow(),
            FinalKey = outcome.Findings?.FinalKey,
            Starts = 0,
            MayHaveActed = false
        };

        if (outcome.Omission is { } omission)
            change.Move(WithOmission(tried, omission), JobPageState.Skipped);
        else if (outcome.Error is { } error)
            Record(change, WithError(tried, error), outcome.IsWorthAnotherTry);
        else
            change.Move(WithResult(tried, outcome.Result!, blob), JobPageState.Completed);
    }

    private static void Record(JobChange change, JobPage failed, bool isWorthAnotherTry) =>
        change.Move(
            failed,
            isWorthAnotherTry && failed.Attempts < MostAttempts
                ? JobPageState.Pending
                : JobPageState.Failed);

    private static JobPage WithOmission(JobPage page, PageOmission omission) =>
        page with
        {
            Error = WithoutNull(omission.Message),
            ErrorCode = omission.Code
        };

    private static JobPage WithError(JobPage page, CrawlstoneError error) =>
        page with
        {
            Attempts = page.Attempts + 1,
            Error = WithoutNull(error.Message),
            ErrorCode = ErrorCatalog.Of(error.Code).Code
        };

    // An earlier try may have left its error
    private static JobPage WithResult(JobPage page, ScrapeResult result, string? blob) =>
        page with
        {
            Error = null,
            ErrorCode = null,
            StatusCode = result.StatusCode,
            Title = WithoutNull(result.Metadata.Title),
            Rung = result.Fetch.Rung,
            IsFromCache = result.Fetch.Cache is CacheStatus.Hit,
            ResultBlob = blob,
            Files = result.FileTokens
        };

    private async Task<string?> SaveResultAsync(
        IDocumentSession session, ScrapeResult? result, CancellationToken cancellationToken)
    {
        if (result is null) return null;

        var json = JsonSerializer.SerializeToUtf8Bytes(result, CrawlstoneJson.Options);
        using var content = new MemoryStream(json, writable: false);

        var expiresAt = time.GetUtcNow() + BlobLifetime;

        foreach (var file in result.FileTokens)
        {
            await blobs.KeepUntilAsync(session, file, expiresAt, cancellationToken);
        }

        return await blobs.SaveAsync(session, content, ResultType, expiresAt, cancellationToken);
    }

    private async Task DeleteAsync(
        IDocumentSession session, string? blob, ScrapeResult? result, CancellationToken cancellationToken)
    {
        string[] tokens = [.. result?.FileTokens ?? [], .. blob is null ? [] : new[] { blob }];

        foreach (var token in tokens)
        {
            await blobs.DeleteAsync(session, token, cancellationToken);
        }
    }

    // Postgres refuses the null character in JSON
    private static string? WithoutNull(string? text) => text?.Replace("\0", "", StringComparison.Ordinal);
}
