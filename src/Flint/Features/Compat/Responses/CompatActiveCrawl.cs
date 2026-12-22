namespace Flint.Features.Compat.Responses;

/// <summary>A crawl that runs. Flint has no teams, so the key stands for one.</summary>
public sealed record CompatActiveCrawl(
    Guid Id,
    Guid? TeamId,
    string? Url,
    CompatCrawlOptions Options
);
