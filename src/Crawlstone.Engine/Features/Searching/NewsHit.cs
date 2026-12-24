using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Searching;

public sealed record NewsHit(
    int Position,
    string Url,
    string Title,
    string? Description,
    string? Date,
    string? ImageUrl,
    string? Category = null,
    ScrapeResult? Page = null);
