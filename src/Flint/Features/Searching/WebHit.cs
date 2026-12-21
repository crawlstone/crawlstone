using Flint.Features.Scraping;

namespace Flint.Features.Searching;

public sealed record WebHit(
    int Position,
    string Url,
    string Title,
    string? Description,
    string? Category = null,
    ScrapeResult? Page = null);
