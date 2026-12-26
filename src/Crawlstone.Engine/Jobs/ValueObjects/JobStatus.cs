namespace Crawlstone.Engine.Jobs.ValueObjects;

/// <summary>
/// Whether a job runs, or how it ended.
/// </summary>
public enum JobStatus
{
    /// <summary>
    /// Pages are still pending or being scraped.
    /// </summary>
    Running,

    /// <summary>
    /// Every page was dealt with, failed ones included.
    /// </summary>
    Completed,

    /// <summary>
    /// The job could not go on, for a reason that holds for all of its pages.
    /// </summary>
    Failed,

    /// <summary>
    /// Someone cancelled the job.
    /// </summary>
    Cancelled
}
