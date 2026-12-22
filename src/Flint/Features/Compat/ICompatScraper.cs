using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Callers;

namespace Flint.Features.Compat;

/// <summary>Runs a scrape a Firecrawl client asked for.</summary>
public interface ICompatScraper
{
    Task<CompatScrapeResponse> ScrapeAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
