using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Firecrawl.Parse;

/// <summary>
/// Reads a file a Firecrawl client sent.
/// </summary>
public interface ICompatParser
{
    /// <summary>
    /// Reads the file in the form of the request; nothing it names is ever fetched.
    /// </summary>
    Task<CompatScrapeResponse> ParseAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
