using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Fetching.Judging;
using Crawlstone.Engine.Features.Scraping.Caching;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>Finds the page that came as a success but gave no text, which a caller takes for an empty one.</summary>
internal static class MissingText
{
    private const string Warning = "The page has content, but no text was found in it.";

    public static bool IsIn(ScrapeRequest request, ObtainedPage obtained, PageContent content)
    {
        if (content.Markdown is not { } markdown || !string.IsNullOrWhiteSpace(markdown)) return false;

        // A caller's own selectors may well leave nothing
        if (request.Content is not { Include.Count: 0, Exclude.Count: 0 }) return false;

        // A fetch that found no page has mostly said why
        var isUntold = obtained.IsFound || obtained.Outcome.Warnings.Count == 0;
        var page = obtained.Outcome.Page;

        return isUntold && page.StatusCode is >= 200 and < 300 && PageJudge.HasText(page);
    }

    public static IReadOnlyList<string> WarningsOf(ScrapeRequest request, ObtainedPage obtained, PageContent content) =>
        IsIn(request, obtained, content)
            ? [Warning]
            : [];
}
