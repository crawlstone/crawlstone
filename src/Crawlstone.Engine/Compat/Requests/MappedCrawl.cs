using Crawlstone.Engine.Jobs;

namespace Crawlstone.Engine.Compat.Requests;

// Firecrawl's crawl as Crawlstone's own, and what was lost on the way
internal sealed record MappedCrawl(CrawlRequest Request, IReadOnlyList<string> Warnings);
