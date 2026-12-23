using Crawlstone.Features.Fetching;
using Crawlstone.Infrastructure.Callers;

namespace Crawlstone.Features.Scraping;

public static class ScraperExtensions
{
    extension(IScraper scraper)
    {
        /// <summary>For a caller who tries only once and holds nothing for it.</summary>
        public Task<ScrapeResult> ScrapeAsync(
            ScrapeRequest request, Caller caller, CancellationToken cancellationToken) =>
            scraper.ScrapeAsync(request, caller, new ActionProgress(), steps: null, cancellationToken);
    }
}
