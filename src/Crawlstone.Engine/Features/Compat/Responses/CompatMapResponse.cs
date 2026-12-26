namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The addresses of a site.
/// </summary>
/// <param name="Links">The addresses, as Firecrawl documents them.</param>
/// <param name="Warning">What the caller should know about the map, <c>null</c> when nothing.</param>
public sealed record CompatMapResponse(IReadOnlyList<CompatMapLink> Links, string? Warning)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// The same addresses as SDKs before 1.14.3 read them.
    /// </summary>
    public CompatMapData Data => new([.. Links.Select(link => link.Url)]);
}
