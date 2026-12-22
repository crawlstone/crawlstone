using Flint.Features.Content;
using Flint.Features.Fetching.Http;
using Flint.Features.Scraping.Caching;

namespace Flint.Features.Scraping;

/// <summary>Finds the page that came as a success but gave no text, which a caller takes for an empty one.</summary>
internal static class MissingText
{
    private const string Warning = "The page has content, but no text was found in it.";

    public static bool IsIn(ScrapeRequest request, ObtainedPage obtained, PageContent content)
    {
        var page = obtained.Outcome.Page;
        var isPage = page is { StatusCode: >= 200 and < 300, Body.Length: > 0 } && MediaTypes.IsHtml(page.ContentType);

        // A caller's own selectors may well leave nothing
        var isWhole = request.Content is { Include.Count: 0, Exclude.Count: 0 };

        // Any other fetch has said already what is wrong
        return isPage && isWhole && obtained.IsFound && content.Markdown is { } text && string.IsNullOrWhiteSpace(text);
    }

    public static IReadOnlyList<string> WarningsOf(ScrapeRequest request, ObtainedPage obtained, PageContent content) =>
        IsIn(request, obtained, content)
            ? [Warning]
            : [];
}
