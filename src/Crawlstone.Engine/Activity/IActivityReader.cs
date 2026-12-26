using Crawlstone.Engine.Activity.Summary;

namespace Crawlstone.Engine.Activity;

/// <summary>
/// Reads what the activity page shows.
/// </summary>
public interface IActivityReader
{
    /// <summary>
    /// The requests of the last 24 hours, counted at most 15 seconds ago.
    /// </summary>
    Task<ActivitySummary> GetSummaryAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The newest running jobs, at most 10 of them.
    /// </summary>
    Task<IReadOnlyList<RunningJob>> ListRunningJobsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// One notice for each current outage: all enabled proxies unavailable, and search unavailable.
    /// </summary>
    Task<IReadOnlyList<ActivityNotice>> ListNoticesAsync(CancellationToken cancellationToken);
}
