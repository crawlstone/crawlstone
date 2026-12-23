using Crawlstone.Features.Compat.Responses;
using Crawlstone.Infrastructure.Callers;

namespace Crawlstone.Features.Compat;

/// <summary>Runs a scrape a Firecrawl client asked for.</summary>
public interface ICompatScraper
{
    Task<CompatScrapeResponse> ScrapeAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
