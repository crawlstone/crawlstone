namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// Asks to scrape a page of a job; for a page that is not dispatched it does nothing.
/// </summary>
/// <param name="JobId">The job of the page.</param>
/// <param name="PageId">The page to scrape.</param>
/// <param name="Waits">Whether the page is known to wait for long, which it then does in a queue of its own.</param>
public sealed record ScrapeJobPage(Guid JobId, Guid PageId, bool Waits = false);
