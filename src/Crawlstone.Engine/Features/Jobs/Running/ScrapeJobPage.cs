namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// Scrape this page. It carries only the work: for a page that isn't `Dispatched` it does nothing. `Waits` is set once
/// the page is known to wait for long, which it then does in a queue of its own.
/// </summary>
public sealed record ScrapeJobPage(Guid JobId, Guid PageId, bool Waits = false);
