namespace Flint.Features.Jobs.Crawling.Sitemaps;

/// <summary>What a sitemap lists: pages, and other sitemaps when it is an index.</summary>
internal sealed record SitemapFile(IReadOnlyList<Uri> Pages, IReadOnlyList<Uri> Files)
{
    public static SitemapFile Empty { get; } = new([], []);
}
