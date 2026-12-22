namespace Flint.Features.Jobs.Running;

/// <summary>Scrape this page. It carries only the work: for a page that isn't `Dispatched` it does nothing.</summary>
public sealed record ScrapeJobPage(Guid JobId, Guid PageId);
