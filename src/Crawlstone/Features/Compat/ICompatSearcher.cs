using Crawlstone.Features.Compat.Responses;
using Crawlstone.Infrastructure.Callers;

namespace Crawlstone.Features.Compat;

/// <summary>Runs a search a Firecrawl client asked for.</summary>
public interface ICompatSearcher
{
    Task<CompatSearchResponse> SearchAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
