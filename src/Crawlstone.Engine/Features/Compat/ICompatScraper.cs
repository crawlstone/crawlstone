using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Runs a scrape a Firecrawl client asked for.</summary>
public interface ICompatScraper
{
    Task<CompatScrapeResponse> ScrapeAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
