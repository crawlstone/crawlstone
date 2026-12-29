namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// The open pages of the calling key's jobs, each of which Firecrawl calls a job.
/// </summary>
/// <param name="JobsInQueue">The pages that run or wait.</param>
/// <param name="ActiveJobsInQueue">The pages that run.</param>
/// <param name="WaitingJobsInQueue">The pages that wait.</param>
/// <param name="MaxConcurrency">How many scrapes may run at once.</param>
/// <param name="MostRecentSuccess">
/// When the key's newest request that succeeded began, <c>null</c> when none did in the last 24 hours.
/// </param>
public sealed record CompatQueueStatus(
    int JobsInQueue,
    int ActiveJobsInQueue,
    int WaitingJobsInQueue,
    int MaxConcurrency,
    DateTimeOffset? MostRecentSuccess
)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;
}
