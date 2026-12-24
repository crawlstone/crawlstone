using Crawlstone.Engine.Features.Jobs;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>Firecrawl's crawl as Crawlstone's own, and what was lost on the way.</summary>
internal sealed record MappedCrawl(CrawlRequest Request, IReadOnlyList<string> Warnings);
