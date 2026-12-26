namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

// Pages, and other sitemaps for an index; not whole when the file was too long or broke off
internal sealed record SitemapFile(
    IReadOnlyList<ListedPage> Pages,
    IReadOnlyList<Uri> Files,
    bool IsWhole
)
{
    public static SitemapFile Empty { get; } = new([], [], IsWhole: true);

    public bool IsEmpty => Pages.Count + Files.Count == 0;
}
