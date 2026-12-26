namespace Crawlstone.Engine.Features.Jobs;

// The database keeps the number, so a new state goes at the end
/// <summary>
/// Where a page of a job stands.
/// </summary>
public enum JobPageState
{
    /// <summary>
    /// Waits for its turn within the job.
    /// </summary>
    Pending,

    /// <summary>
    /// A message carries the page to a worker.
    /// </summary>
    Dispatched,

    /// <summary>
    /// The page was scraped.
    /// </summary>
    Completed,

    /// <summary>
    /// Scraping the page failed.
    /// </summary>
    Failed,

    /// <summary>
    /// Left out on purpose, because of robots.txt for example.
    /// </summary>
    Skipped,

    /// <summary>
    /// The job ended before the page was done.
    /// </summary>
    Cancelled
}
