namespace Crawlstone.Engine.Features.Jobs.Events;

/// <summary>
/// The job could not go on; a single page that fails does not fail its job.
/// </summary>
/// <param name="Reason">Why the job failed.</param>
/// <param name="Total">The pages of the job without the skipped ones.</param>
/// <param name="Completed">The pages that were scraped.</param>
/// <param name="Failed">The pages that failed.</param>
/// <param name="ExpiresAt">From when on the pages and their results are deleted.</param>
/// <param name="WithoutActions">The completed pages that were read without the job's actions.</param>
public sealed record JobFailed(
    string Reason,
    int Total,
    int Completed,
    int Failed,
    DateTimeOffset ExpiresAt,
    int WithoutActions = 0
);
