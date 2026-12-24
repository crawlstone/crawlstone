using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>Firecrawl's options as Crawlstone's own, and what was lost on the way.</summary>
internal sealed record MappedOptions(ScrapeOptions Options, IReadOnlyList<string> Warnings);
