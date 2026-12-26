using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Requests;

// Firecrawl's options as Crawlstone's own, and what was lost on the way
internal sealed record MappedOptions(ScrapeOptions Options, IReadOnlyList<string> Warnings);
