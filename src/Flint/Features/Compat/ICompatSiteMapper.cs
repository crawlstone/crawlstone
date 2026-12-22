using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Callers;

namespace Flint.Features.Compat;

/// <summary>Runs a map a Firecrawl client asked for.</summary>
public interface ICompatSiteMapper
{
    Task<CompatMapResponse> MapAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
