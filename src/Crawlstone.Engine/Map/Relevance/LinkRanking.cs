using Crawlstone.Engine.Map.Results;

namespace Crawlstone.Engine.Map.Relevance;

// Puts the links that fit a search first; none is left out, and equals keep their order
internal static class LinkRanking
{
    // A search of single letters would look through every link hundreds of times
    private const int MostWords = 20;

    public static IReadOnlyList<MapLink> Rank(
        IReadOnlyList<MapLink> links, string search, CancellationToken cancellationToken)
    {
        var phrase = SearchText.Of(search);
        if (phrase.IsEmpty) return links;

        var words = phrase.Words
            .Distinct(StringComparer.Ordinal)
            .Take(MostWords)
            .ToList();

        return
        [
            .. links
                .Select(link => (Link: link, Fit: FitOf(link)))
                .OrderByDescending(scored => scored.Fit)
                .Select(scored => scored.Link)
        ];

        LinkFit FitOf(MapLink link)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var title = SearchText.Of(link.Title);
            var path = SearchText.Of(Uri.UnescapeDataString(link.Url.AbsolutePath));
            var description = SearchText.Of(link.Description);

            return new LinkFit(
                InTitle: title.HasPhrase(phrase),
                InPath: path.HasPhrase(phrase),
                Words: words.Count(word => title.Has(word) || path.Has(word) || description.Has(word)));
        }
    }
}
