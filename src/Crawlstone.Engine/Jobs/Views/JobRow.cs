using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Views;

/// <summary>
/// One job as the list shows it.
/// </summary>
/// <param name="Id">Unique identifier of the job.</param>
/// <param name="Kind">Whether the job is a crawl or a batch.</param>
/// <param name="Status">Whether the job runs, or how it ended.</param>
/// <param name="Url">The address a crawl starts at, <c>null</c> for a batch.</param>
/// <param name="Host">The host of the crawl's start or of the batch's first address, <c>null</c> without one.</param>
/// <param name="Total">The pages of the job without the skipped ones.</param>
/// <param name="Done">The pages that were scraped or failed.</param>
/// <param name="Failed">The pages that failed.</param>
/// <param name="StartedAt">When the job was started.</param>
/// <param name="FinishedAt">When the job ended, <c>null</c> while it runs.</param>
/// <param name="ExpiresAt">
/// From when on the pages and their results are deleted, <c>null</c> while the job runs.
/// </param>
/// <param name="StartedBy">The name of the key or dashboard member who started the job.</param>
/// <param name="Warning">The job's warning, or how many it has; <c>null</c> without one.</param>
public sealed record JobRow(
    Guid Id,
    JobKind Kind,
    JobStatus Status,
    Uri? Url,
    string? Host,
    int Total,
    int Done,
    int Failed,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    DateTimeOffset? ExpiresAt,
    string? StartedBy,
    string? Warning = null);
