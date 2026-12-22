using Flint.Features.Fetching;
using Flint.Infrastructure.Callers;

namespace Flint.Features.Scraping;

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
