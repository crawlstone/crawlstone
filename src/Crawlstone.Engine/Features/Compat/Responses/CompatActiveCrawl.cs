namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// A crawl that runs.
/// </summary>
/// <param name="Id">Unique identifier of the crawl.</param>
/// <param name="TeamId">The id of the calling key, which stands for a team.</param>
/// <param name="Url">The start address of the crawl.</param>
/// <param name="Options">What the crawl was started with.</param>
public sealed record CompatActiveCrawl(
    Guid Id,
    Guid? TeamId,
    string? Url,
    CompatCrawlOptions Options
);
