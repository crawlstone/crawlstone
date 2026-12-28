using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Scrape;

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
