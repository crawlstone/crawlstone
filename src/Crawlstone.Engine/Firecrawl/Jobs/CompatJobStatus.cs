using Crawlstone.Engine.Firecrawl.Scrape;

namespace Crawlstone.Engine.Firecrawl.Jobs;

/// <summary>
/// How a job is doing, with a part of its documents, flat as Firecrawl has it.
/// </summary>
public sealed record CompatJobStatus
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// Unique identifier of the job.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// <c>scraping</c>, <c>completed</c>, <c>failed</c> or <c>cancelled</c>.
    /// A client asks again until it reads one of the last three.
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// The pages of the job without those that failed or were skipped.
    /// It equals <see cref="Completed"/> once the job has ended.
    /// </summary>
    public required int Total { get; init; }

    /// <summary>
    /// The pages that are done.
    /// </summary>
    public required int Completed { get; init; }

    /// <summary>
    /// The credits used, one for each completed page.
    /// </summary>
    public required int CreditsUsed { get; init; }

    /// <summary>
    /// When the job was started.
    /// </summary>
    public required DateTime CreatedAt { get; init; }

    /// <summary>
    /// When the job ended, <c>null</c> while it runs.
    /// </summary>
    public DateTime? CompletedAt { get; init; }

    /// <summary>
    /// How many seconds the job took, or has run by now.
    /// </summary>
    public required double Duration { get; init; }

    /// <summary>
    /// When the job is deleted; while it runs, the earliest that can be.
    /// </summary>
    public required DateTime ExpiresAt { get; init; }

    /// <summary>
    /// Why the job failed, <c>null</c> otherwise.
    /// </summary>
    public string? Error { get; init; }

    // As Firecrawl's other answers have it; its docs know none of a job
    /// <summary>
    /// What the caller should know about the start and the pages, <c>null</c> when nothing.
    /// </summary>
    public string? Warning { get; init; }

    // The SDK follows it until there is none
    /// <summary>
    /// The address of the next part of the documents, <c>null</c> when there is none now.
    /// It can be set while the job runs.
    /// </summary>
    public string? Next { get; init; }

    /// <summary>
    /// The documents of this part, in the order the pages were completed.
    /// So <c>skip</c> with the number a client has brings what came since.
    /// </summary>
    public required IReadOnlyList<CompatDocument> Data { get; init; }
}
