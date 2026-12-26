using Crawlstone.Engine.Firecrawl.Responses;
using Crawlstone.Engine.Security.Callers;

namespace Crawlstone.Engine.Firecrawl;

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
