namespace Crawlstone.Engine.Features.Activity;

/// <summary>What a caller asked for. The log stores the number, so a new kind goes at the end.</summary>
public enum RequestKind
{
    Scrape,
    Search,
    Map,
    Crawl,
    Batch,
    JobPage
}
