using Crawlstone.Infrastructure.Callers;

namespace Crawlstone.Features.Mapping;

public interface ISiteMapper
{
    /// <summary>Lists a site's URLs; a failure is a CrawlstoneException.</summary>
    Task<MapResult> MapAsync(MapRequest request, Caller caller, CancellationToken cancellationToken);
}
