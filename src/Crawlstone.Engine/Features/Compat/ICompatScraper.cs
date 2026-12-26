using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// Runs a scrape a Firecrawl client asked for.
/// </summary>
public interface ICompatScraper
{
    /// <summary>
    /// Scrapes the page the body of the request asks for.
    /// </summary>
    Task<CompatScrapeResponse> ScrapeAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
