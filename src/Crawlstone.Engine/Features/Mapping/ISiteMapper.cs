using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Mapping;

public interface ISiteMapper
{
    /// <summary>Lists a site's URLs; a failure is a CrawlstoneException.</summary>
    Task<MapResult> MapAsync(MapRequest request, Caller caller, CancellationToken cancellationToken);
}
