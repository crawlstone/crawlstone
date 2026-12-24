using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Runs a search a Firecrawl client asked for.</summary>
public interface ICompatSearcher
{
    Task<CompatSearchResponse> SearchAsync(HttpRequest request, Caller caller, CancellationToken cancellationToken);
}
