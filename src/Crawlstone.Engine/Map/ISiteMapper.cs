using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Map.Results;

namespace Crawlstone.Engine.Map;

/// <summary>
/// Maps a site: finds the addresses of its pages.
/// </summary>
public interface ISiteMapper
{
    /// <summary>
    /// Lists the addresses of a site.
    /// A failure is a <c>CrawlstoneException</c>.
    /// </summary>
    Task<MapResult> MapAsync(MapRequest request, Caller caller, CancellationToken cancellationToken);
}
