using System.Text.Json;
using Flint.Features.Jobs.Requests;
using Flint.Features.Scraping;
using Flint.Infrastructure.Blobs;
using Flint.Infrastructure.Errors;
using Flint.Infrastructure.Json;
using Marten;

namespace Flint.Features.Jobs.Running;

/// <summary>Records what became of a page and lets the job go on, once per page however often it is told.</summary>
public sealed class PageFinisher(JobChanges changes, IBlobStore blobs, TimeProvider time)
{
    private const string ResultType = "application/json";

    private const int MostAttempts = 2;

    // The job decides when its results go; this only cleans up what it left behind
    private static readonly TimeSpan BlobLifetime = TimeSpan.FromDays(400);

    public async Task FinishAsync(Guid jobId, Guid pageId, PageOutcome outcome, CancellationToken cancellationToken)
    {
        await using var session = changes.Open();

        // Before the lock, since megabytes take their time; without a commit the blob was never there
        var blob = await SaveResultAsync(session, outcome.Result, cancellationToken);

        var change = await changes.LockAsync(session, jobId, cancellationToken);
        if (change is null) return;

        var page = await session.LoadAsync<JobPage>(pageId, cancellationToken);
        if (page is not { State: JobPageState.Dispatched }) return;

        var job = await session.LoadAsync<Job>(jobId, cancellationToken);

        Record(change, page, outcome, blob);
        await change.AdvanceAsync(JobRequests.ConcurrencyOf(job!), cancellationToken);
        await changes.SaveAsync(change, cancellationToken);
    }

    private void Record(JobChange change, JobPage page, PageOutcome outcome, string? blob)
    {
        var tried = page with
        {
            DurationMs = (long)outcome.Duration.TotalMilliseconds,
            FetchedAt = time.GetUtcNow(),
            Starts = 0
        };

        if (outcome.Error is { } error)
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

    private static JobPage WithError(JobPage page, FlintError error) =>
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
            ResultBlob = blob
        };

    private async Task<string?> SaveResultAsync(
        IDocumentSession session, ScrapeResult? result, CancellationToken cancellationToken)
    {
        if (result is null) return null;

        var json = JsonSerializer.SerializeToUtf8Bytes(result, FlintJson.Options);
        using var content = new MemoryStream(json, writable: false);

        return await blobs.SaveAsync(
            session, content, ResultType, time.GetUtcNow() + BlobLifetime, cancellationToken);
    }

    // Postgres refuses the null character in JSON
    private static string? WithoutNull(string? text) => text?.Replace("\0", "", StringComparison.Ordinal);
}
