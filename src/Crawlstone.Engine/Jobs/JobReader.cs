using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Scrape.Results;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// Reads jobs for a caller: an API key sees its own, a member of the dashboard all.
/// </summary>
public sealed class JobReader(
    IDocumentStore store, IBlobStore blobs, IOptionsMonitor<JobsOptions> options, TimeProvider time)
{
    // Of results in one answer, before compression
    private const long MaxContentBytes = 10_000_000;

    /// <summary>
    /// The caller's job.
    /// Another caller's job is <c>not_found</c> too, so nobody learns that it exists.
    /// </summary>
    public async Task<JobSummary> GetAsync(Guid id, Caller caller, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var stored = await session.LoadAsync<Job>(id, cancellationToken);
        var job = EnsureVisible(stored, caller);
        var progress = await session.LoadAsync<JobProgress>(id, cancellationToken);

        return SummaryOf(job, progress);
    }

    /// <summary>
    /// The caller's jobs, the newest first.
    /// </summary>
    public async Task<ItemPage<JobSummary>> ListAsync(
        JobFilter filter, Caller caller, CancellationToken cancellationToken)
    {
        var limit = ListRules.LimitOf(filter.Limit);

        await using var session = store.QuerySession();
        var jobs = await Filtered(session.Query<Job>(), filter, caller)
            .OrderByDescending(job => job.Id)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);

        var ids = jobs.Select(job => job.Id);
        var progresses = await session.LoadManyAsync<JobProgress>(cancellationToken, ids);
        var progressOf = progresses.ToDictionary(progress => progress.Id);

        var items = jobs
            .Take(limit)
            .Select(job => SummaryOf(job, progressOf.GetValueOrDefault(job.Id)))
            .ToList();
        var next = jobs.Count > limit
            ? ListRules.CursorOf(items[^1].Id)
            : null;

        return new ItemPage<JobSummary>(items, next);
    }

    /// <summary>
    /// The pages of the caller's job in order of discovery, or the completed ones in the order they were completed.
    /// Fails with <c>not_found</c> once the pages have expired, since an empty list would say that there were none.
    /// </summary>
    public async Task<ItemPage<JobPageResult>> ListPagesAsync(
        Guid id, JobPageFilter filter, Caller caller, CancellationToken cancellationToken)
    {
        var limit = ListRules.LimitOf(filter.Limit);

        await using var session = store.QuerySession();
        var stored = await session.LoadAsync<Job>(id, cancellationToken);
        var job = EnsureVisible(stored, caller);
        EnsureNotExpired(job);

        var pages = await Listed(session.Query<JobPage>(), id, filter)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);

        var asked = pages
            .Take(limit)
            .ToList();
        var items = filter.Include is JobPageExtra.Content
            ? await WithContentAsync(job, asked, cancellationToken)
            : [.. asked.Select(page => ResultOf(page, content: null))];
        var next = pages.Count > items.Count
            ? CursorOf(pages[items.Count - 1], filter)
            : null;

        // The sweep may have taken pages while they were read, and a list that lacks some would pass for a whole one
        EnsureNotExpired(job);

        return new ItemPage<JobPageResult>(items, next);
    }

    /// <summary>
    /// The scrape result of the page, <c>null</c> when it has none or it has expired.
    /// </summary>
    public async Task<ScrapeResult?> ReadResultAsync(JobPage page, CancellationToken cancellationToken)
    {
        await using var blob = page.ResultBlob is { } token
            ? await blobs.OpenAsync(token, cancellationToken)
            : null;

        return blob is null
            ? null
            : await ReadAsync(blob, cancellationToken);
    }

    private void EnsureNotExpired(Job job)
    {
        if (job.ExpiresAt <= time.GetUtcNow()) throw Expired();
    }

    private static Job EnsureVisible(Job? job, Caller caller) =>
        job is null || !IsVisible(job, caller)
            ? throw NotFound("There is no such job.")
            : job;

    private static bool IsVisible(Job job, Caller caller) =>
        caller.Kind is CallerKind.User || (caller.KeyId is { } key && job.KeyId == key);

    private static IQueryable<Job> Filtered(IQueryable<Job> jobs, JobFilter filter, Caller caller)
    {
        if (caller.Kind is not CallerKind.User)
        {
            var key = caller.KeyId ?? Guid.Empty;
            jobs = jobs.Where(job => job.KeyId == key);
        }

        if (filter.Kind is { } kind) jobs = jobs.Where(job => job.Kind == kind);
        if (filter.Status is { } status) jobs = jobs.Where(job => job.Status == status);
        if (ListRules.IdOf(filter.After) is { } after) jobs = jobs.Where(job => job.Id.CompareTo(after) < 0);

        return jobs;
    }

    // By discovery a page that ends after those behind it would come up where a caller has already been
    private static IQueryable<JobPage> Listed(IQueryable<JobPage> pages, Guid jobId, JobPageFilter filter)
    {
        var after = ListRules.PlaceOf(filter.After) ?? 0;
        pages = pages.Where(page => page.JobId == jobId);
        if (filter.State is { } state) pages = pages.Where(page => page.State == state);

        return filter.State is JobPageState.Completed
            ? pages
                .Where(page => page.Place > after)
                .OrderBy(page => page.Place)
            : pages
                .Where(page => page.Ordinal > after)
                .OrderBy(page => page.Ordinal);
    }

    private static string CursorOf(JobPage last, JobPageFilter filter) =>
        ListRules.CursorOf(filter.State is JobPageState.Completed ? last.Place!.Value : last.Ordinal);

    // At least one, however large it is, or the caller would never get past it
    private async Task<List<JobPageResult>> WithContentAsync(
        Job job, List<JobPage> pages, CancellationToken cancellationToken)
    {
        // While it runs, the earliest there can be
        var expiresAt = job.ExpiresAt ?? time.GetUtcNow().AddHours(options.CurrentValue.RetentionHours);
        var results = new List<JobPageResult>();
        var size = 0L;

        foreach (var page in pages)
        {
            await using var blob = page.ResultBlob is { } token
                ? await blobs.OpenAsync(token, cancellationToken) ?? throw Expired()
                : null;

            size += blob?.Size ?? 0;
            if (size > MaxContentBytes && results.Count > 0) break;

            var content = blob is null
                ? null
                : await ReadAsync(blob, cancellationToken);
            results.Add(ResultOf(page, content?.WithFilesUntil(expiresAt)));
        }

        return results;
    }

    private static async Task<ScrapeResult?> ReadAsync(Blob blob, CancellationToken cancellationToken) =>
        await JsonSerializer.DeserializeAsync<ScrapeResult>(blob.Content, CrawlstoneJson.Options, cancellationToken);

    internal static JobPageResult ResultOf(JobPage page, ScrapeResult? content) =>
        new()
        {
            Id = page.Id,
            Url = page.Url,
            State = page.State,
            StatusCode = page.StatusCode,
            Title = page.Title,
            Rung = page.Rung,
            DurationMs = page.DurationMs,
            FetchedAt = page.FetchedAt,
            Error = page.Error,
            ErrorCode = page.ErrorCode,
            Content = content
        };

    internal static JobSummary SummaryOf(Job job, JobProgress? progress)
    {
        // Two reads: a job that ends in between has its last counts in both
        var (total, completed, failed, withoutActions) = job.Status is JobStatus.Running && progress is not null
            ? (progress.Total, progress.Completed, progress.Failed, progress.WithoutActions)
            : (job.Total, job.Completed, job.Failed, job.WithoutActions);

        return new JobSummary(
            Id: job.Id,
            Kind: job.Kind,
            Status: job.Status,
            Url: job.Url,
            Total: total,
            Completed: completed,
            Failed: failed,
            StartedAt: job.StartedAt,
            FinishedAt: job.FinishedAt,
            ExpiresAt: job.ExpiresAt,
            Error: job.Error,
            Warnings: JobWarnings.Of(job.Warnings ?? [], withoutActions));
    }

    private static CrawlstoneException Expired() => NotFound("The pages of this job have expired.");

    private static CrawlstoneException NotFound(string message) =>
        new(new CrawlstoneError(ErrorCode.NotFound, message));
}
