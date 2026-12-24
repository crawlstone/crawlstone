namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>
/// What a sitemap lists: pages, and other sitemaps when it is an index. It is not whole when it was too long or broke
/// off.
/// </summary>
internal sealed record SitemapFile(
    IReadOnlyList<ListedPage> Pages,
    IReadOnlyList<Uri> Files,
    bool IsWhole
)
{
    public static SitemapFile Empty { get; } = new([], [], IsWhole: true);

    public bool IsEmpty => Pages.Count + Files.Count == 0;
}
