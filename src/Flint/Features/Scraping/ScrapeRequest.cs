using Flint.Features.Content;
using Flint.Features.Fetching;

namespace Flint.Features.Scraping;

/// <summary>One page to scrape, as both APIs hand it to the scraper.</summary>
public sealed record ScrapeRequest(
    Uri Url,
    IReadOnlyList<FormatRequest> Formats,
    ContentOptions Content,
    BrowserOptions Browser,
    RequestOptions Request,
    CacheOptions Cache,
    DocumentOptions Documents);
