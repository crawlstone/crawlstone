using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// Firecrawl's options as Crawlstone's own, and what was lost on the way
internal sealed record MappedOptions(ScrapeOptions Options, IReadOnlyList<string> Warnings)
{
    // Whether a page that is not in the cache is the failure of a lockdown
    public bool IsLockdown { get; init; }
}
