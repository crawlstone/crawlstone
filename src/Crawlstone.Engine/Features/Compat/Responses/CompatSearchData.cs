namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The hits of a search by source.
/// A source that was not asked for is left out.
/// </summary>
/// <param name="Web">The web pages found.</param>
/// <param name="News">The news found.</param>
/// <param name="Images">The images found.</param>
public sealed record CompatSearchData(
    IReadOnlyList<CompatWebHit>? Web,
    IReadOnlyList<CompatNewsHit>? News,
    IReadOnlyList<CompatImageHit>? Images);
