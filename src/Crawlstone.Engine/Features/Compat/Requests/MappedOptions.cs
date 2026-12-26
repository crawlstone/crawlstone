using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Compat.Requests;

// Firecrawl's options as Crawlstone's own, and what was lost on the way
internal sealed record MappedOptions(ScrapeOptions Options, IReadOnlyList<string> Warnings);
