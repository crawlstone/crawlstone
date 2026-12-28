using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Firecrawl.Search;

/// <summary>
/// Runs a search a Firecrawl client asked for.
/// </summary>
public interface ICompatSearcher
{
    /// <summary>
    /// Runs the search the body of the request asks for.
    /// </summary>
    Task<CompatSearchResponse> SearchAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
