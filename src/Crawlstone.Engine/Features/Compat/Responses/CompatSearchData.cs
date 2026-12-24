namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>The hits by source; a source that was not asked for is left out.</summary>
public sealed record CompatSearchData(
    IReadOnlyList<CompatWebHit>? Web,
    IReadOnlyList<CompatNewsHit>? News,
    IReadOnlyList<CompatImageHit>? Images);
