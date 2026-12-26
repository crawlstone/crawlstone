using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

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
