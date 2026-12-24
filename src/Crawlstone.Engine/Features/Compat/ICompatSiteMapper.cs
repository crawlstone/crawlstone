using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Runs a map a Firecrawl client asked for.</summary>
public interface ICompatSiteMapper
{
    Task<CompatMapResponse> MapAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
