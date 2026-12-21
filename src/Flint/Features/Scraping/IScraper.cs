using Flint.Infrastructure.Callers;

namespace Flint.Features.Scraping;

public interface IScraper
{
    /// <summary>Scrapes one page; a failure is a FlintException.</summary>
    Task<ScrapeResult> ScrapeAsync(ScrapeRequest request, Caller caller, CancellationToken cancellationToken);
}
