namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>A crawl that runs. Crawlstone has no teams, so the key stands for one.</summary>
public sealed record CompatActiveCrawl(
    Guid Id,
    Guid? TeamId,
    string? Url,
    CompatCrawlOptions Options
);
