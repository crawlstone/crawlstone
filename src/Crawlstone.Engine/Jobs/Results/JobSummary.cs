using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Results;

/// <summary>
/// The state and page counts of a job.
/// </summary>
/// <param name="Id">Unique identifier of the job.</param>
/// <param name="Kind">Whether the job is a crawl or a batch.</param>
/// <param name="Status">Whether the job runs, or how it ended.</param>
/// <param name="Url">The address a crawl starts at, <c>null</c> for a batch.</param>
/// <param name="Total">The pages of the job without the skipped ones; it grows while a crawl finds more.</param>
/// <param name="Completed">The pages that were scraped.</param>
/// <param name="Failed">The pages that failed.</param>
/// <param name="StartedAt">When the job was started.</param>
/// <param name="FinishedAt">When the job ended, <c>null</c> while it runs.</param>
/// <param name="ExpiresAt">
/// From when on the pages and their results are deleted, <c>null</c> while the job runs.
/// </param>
/// <param name="Error">Why the job failed, <c>null</c> for any other job.</param>
/// <param name="Warnings">What the caller should know about the start and the pages, a sentence each.</param>
public sealed record JobSummary(
    Guid Id,
    JobKind Kind,
    JobStatus Status,
    Uri? Url,
    int Total,
    int Completed,
    int Failed,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    DateTimeOffset? ExpiresAt,
    string? Error,
    IReadOnlyList<string> Warnings);
