namespace Crawlstone.Engine.Features.Jobs.Events;

/// <summary>
/// Someone cancelled the job.
/// </summary>
/// <param name="By">The name of whoever cancelled it.</param>
/// <param name="Total">The pages of the job without the skipped ones.</param>
/// <param name="Completed">The pages that were scraped.</param>
/// <param name="Failed">The pages that failed.</param>
/// <param name="ExpiresAt">From when on the pages and their results are deleted.</param>
/// <param name="WithoutActions">The completed pages that were read without the job's actions.</param>
public sealed record JobCancelled(
    string By,
    int Total,
    int Completed,
    int Failed,
    DateTimeOffset ExpiresAt,
    int WithoutActions = 0
);
