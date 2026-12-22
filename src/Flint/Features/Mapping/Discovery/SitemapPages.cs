namespace Flint.Features.Mapping.Discovery;

/// <summary>What the sitemaps of a site list; not complete when more files were named than could be read.</summary>
internal sealed record SitemapPages(IReadOnlyList<FoundLink> Pages, bool IsComplete)
{
    public static SitemapPages None { get; } = new([], IsComplete: true);

    public SitemapPages With(SitemapPages others) =>
        new([.. Pages, .. others.Pages], IsComplete && others.IsComplete);
}
