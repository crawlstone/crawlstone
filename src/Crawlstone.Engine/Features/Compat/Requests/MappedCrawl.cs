using Crawlstone.Engine.Features.Jobs;

namespace Crawlstone.Engine.Features.Compat.Requests;

// Firecrawl's crawl as Crawlstone's own, and what was lost on the way
internal sealed record MappedCrawl(CrawlRequest Request, IReadOnlyList<string> Warnings);
