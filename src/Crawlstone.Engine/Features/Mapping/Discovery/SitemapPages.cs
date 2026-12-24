namespace Crawlstone.Engine.Features.Mapping.Discovery;

/// <summary>What the sitemaps of a site list; not complete when a file was left out or read in part.</summary>
internal sealed record SitemapPages(IReadOnlyList<FoundLink> Pages, bool IsComplete)
{
    public static SitemapPages None { get; } = new([], IsComplete: true);

    public SitemapPages With(SitemapPages others) =>
        new([.. Pages, .. others.Pages], IsComplete && others.IsComplete);
}
