namespace Crawlstone.Engine.Features.Activity;

/// <summary>What the activity page shows.</summary>
public interface IActivityReader
{
    /// <summary>The last 24 hours, at most 15 seconds old.</summary>
    Task<ActivitySummary> GetSummaryAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<RunningJob>> ListRunningJobsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ActivityNotice>> ListNoticesAsync(CancellationToken cancellationToken);
}
