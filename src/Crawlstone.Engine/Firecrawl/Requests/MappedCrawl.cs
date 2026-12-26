using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Firecrawl.Requests;

// Firecrawl's crawl as Crawlstone's own, and what was lost on the way
internal sealed record MappedCrawl(CrawlRequest Request, IReadOnlyList<string> Warnings);
