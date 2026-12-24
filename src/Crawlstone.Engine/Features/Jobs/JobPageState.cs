namespace Crawlstone.Engine.Features.Jobs;

/// <summary>Where a page of a job stands. The database keeps the number, so a new state goes at the end.</summary>
public enum JobPageState
{
    // Waits for its turn within the job
    Pending,

    // A message carries it to a worker
    Dispatched,
    Completed,
    Failed,

    // Left out on purpose, by robots.txt for example
    Skipped,
    Cancelled
}
