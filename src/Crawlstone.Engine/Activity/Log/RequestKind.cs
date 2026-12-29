namespace Crawlstone.Engine.Activity.Log;

/// <summary>
/// What a caller asked for.
/// </summary>
public enum RequestKind
{
    // The log stores the number, so a new kind goes at the end
    Scrape,
    Search,
    Map,
    Crawl,
    /// <summary>
    /// A scrape of many URLs as one job.
    /// </summary>
    Batch,
    /// <summary>
    /// One page of a crawl or batch job.
    /// </summary>
    JobPage,
    /// <summary>
    /// A file the caller sent along.
    /// </summary>
    Parse
}
