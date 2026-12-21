using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// "¶" beside a heading and "[edit]" behind it are controls, not text
public static class Permalinks
{
    private static readonly string[] AnchorClasses =
        ["headerlink", "anchor", "anchor-link", "header-anchor", "hash-link"];

    private static readonly string[] Marks = ["", "#", "¶", "§", "🔗", "\u200B"];

    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken))
        {
            if (element.HasClass("mw-editsection") || IsPermalink(element)) element.Remove();
        }
    }

    private static bool IsPermalink(IElement element) =>
        element.LocalName == "a"
        && Marks.Contains(element.TextContent.Trim())
        && element.QuerySelector("img") is null
        && (AnchorClasses.Any(element.HasClass) || element.Closest("h1,h2,h3,h4,h5,h6,dt") is not null);
}
