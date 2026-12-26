using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// Runs a map a Firecrawl client asked for.
/// </summary>
public interface ICompatSiteMapper
{
    /// <summary>
    /// Lists the addresses of the site the body of the request names.
    /// </summary>
    Task<CompatMapResponse> MapAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
