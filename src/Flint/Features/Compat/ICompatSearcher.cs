using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Callers;

namespace Flint.Features.Compat;

/// <summary>Runs a search a Firecrawl client asked for.</summary>
public interface ICompatSearcher
{
    Task<CompatSearchResponse> SearchAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
