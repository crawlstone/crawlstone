namespace Crawlstone.Engine.Jobs.Runs;

/// <summary>
/// Scrapes the pages of jobs.
/// </summary>
public interface IPageRunner
{
    /// <summary>
    /// Scrapes the page and records what became of it.
    /// Throws only what nobody expected, or when the token is cancelled; both leave the page as it was.
    /// A <see cref="PagePostponedException"/> passes through too, for a page that has to come back later.
    /// False for a page it left alone, since it has to wait for long and the message did not say so.
    /// </summary>
    Task<bool> RunAsync(ScrapeJobPage message, CancellationToken cancellationToken);
}
