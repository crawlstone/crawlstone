using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Scraping;

public static class ScraperExtensions
{
    extension(IScraper scraper)
    {
        /// <summary>
        /// Scrapes one page for a caller who tries only once and holds nothing for it.
        /// </summary>
        public Task<ScrapeResult> ScrapeAsync(
            ScrapeRequest request, Caller caller, CancellationToken cancellationToken) =>
            scraper.ScrapeAsync(request, caller, new ActionProgress(), steps: null, cancellationToken);
    }
}
