using Flint.Features.Scraping;

namespace Flint.Features.Searching;

public sealed record NewsHit(
    int Position,
    string Url,
    string Title,
    string? Description,
    string? Date,
    string? ImageUrl,
    string? Category = null,
    ScrapeResult? Page = null);
