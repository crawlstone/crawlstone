using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// Removes heading anchors and edit links, which are controls and not text.
/// </summary>
public static class Permalinks
{
    private const int LongestMark = 2;

    private static readonly string[] AnchorClasses =
        ["headerlink", "anchor", "anchor-link", "header-anchor", "hash-link"];

    private static readonly string[] Marks = ["", "#", "¶", "§", "🔗", "\u200B"];

    public static void Remove(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var inHeadings = elements.Within("h1", "h2", "h3", "h4", "h5", "h6", "dt");
        var images = Descendants.Of(elements.Where(element => element.LocalName == "img"));

        foreach (var element in elements)
        {
            if (element.HasClass("mw-editsection") || IsPermalink(element)) element.Remove();
        }

        bool IsPermalink(IElement element) =>
            element.LocalName == "a"
            && sizes[element] <= LongestMark
            && element.TextContent.Trim() is var mark
            && Marks.Contains(mark)
            && !images.AnyIn(element)
            && (mark == "¶" || AnchorClasses.Any(element.HasClass) || inHeadings.Contains(element));
    }
}
