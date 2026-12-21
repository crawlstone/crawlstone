using Flint.Infrastructure.Callers;

namespace Flint.Features.Mapping;

public interface ISiteMapper
{
    /// <summary>Lists a site's URLs; a failure is a FlintException.</summary>
    Task<MapResult> MapAsync(MapRequest request, Caller caller, CancellationToken cancellationToken);
}
