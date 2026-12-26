using Crawlstone.Engine.Activity.Summary;

namespace Crawlstone.Engine.Activity;

/// <summary>
/// The running jobs for the activity page; the feature that runs jobs implements it.
/// </summary>
public interface IRunningJobs
{
    /// <summary>
    /// The newest running jobs, at most <paramref name="most"/> of them.
    /// </summary>
    Task<IReadOnlyList<RunningJob>> ListAsync(int most, CancellationToken cancellationToken);
}
