namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The addresses of a site twice: `Links` as Firecrawl documents them, `Data` as SDKs before 1.14.3 read them.
/// </summary>
public sealed record CompatMapResponse(IReadOnlyList<CompatMapLink> Links, string? Warning)
{
    public bool Success => true;

    public CompatMapData Data => new([.. Links.Select(link => link.Url)]);
}
