using Flint.Features.Fetching;
using Flint.Infrastructure.Callers;

namespace Flint.Features.Scraping;

public interface IScraper
{
    /// <summary>
    /// Scrapes one page; a failure is a FlintException. `progress` tells whether its actions began, also when no answer
    /// comes.
    /// </summary>
    Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, CancellationToken cancellationToken);
}
