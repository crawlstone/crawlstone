namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// What a job does.
/// </summary>
public enum JobKind
{
    /// <summary>
    /// Follows a site from a start address.
    /// </summary>
    Crawl,

    /// <summary>
    /// Scrapes a given list of addresses.
    /// </summary>
    Batch
}
