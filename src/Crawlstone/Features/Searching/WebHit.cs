using Crawlstone.Features.Scraping;

namespace Crawlstone.Features.Searching;

public sealed record WebHit(
    int Position,
    string Url,
    string Title,
    string? Description,
    string? Category = null,
    ScrapeResult? Page = null);
