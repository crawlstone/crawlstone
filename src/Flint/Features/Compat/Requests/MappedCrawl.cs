using Flint.Features.Jobs;

namespace Flint.Features.Compat.Requests;

/// <summary>Firecrawl's crawl as Flint's own, and what was lost on the way.</summary>
internal sealed record MappedCrawl(CrawlRequest Request, IReadOnlyList<string> Warnings);
