namespace Crawlstone.Engine.Map.Discovery;

// What sitemaps list; not complete when a file was left out or read in part, found when one lists any address
internal sealed record SitemapPages(IReadOnlyList<FoundLink> Pages, bool IsComplete, bool IsFound)
{
    public static SitemapPages None { get; } = new([], IsComplete: true, IsFound: false);

    public SitemapPages With(SitemapPages others) =>
        new([.. Pages, .. others.Pages], IsComplete && others.IsComplete, IsFound || others.IsFound);
}
