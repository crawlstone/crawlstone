using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// Cuts out what a caller excludes, then keeps only what they include, in document order.
/// </summary>
public static class SelectorFilter
{
    public static void Exclude(IElement body, IReadOnlyList<string> selectors, CancellationToken cancellationToken)
    {
        foreach (var element in SelectorMatcher.Select(body.Owner!.DocumentElement, selectors, cancellationToken))
        {
            if (element != body && element != body.Owner!.DocumentElement) element.Remove();
        }
    }

    /// <summary>
    /// Keeps only the matches in the body; false when there is none, which leaves it empty.
    /// </summary>
    public static bool Include(IElement body, IReadOnlyList<string> selectors, CancellationToken cancellationToken)
    {
        var matches = SelectorMatcher.Select(body.Owner!.DocumentElement, selectors, cancellationToken);
        if (matches.Contains(body) || matches.Contains(body.Owner!.DocumentElement)) return true;

        // A match inside another one comes with it
        var kept = matches
            .Where(body.Contains)
            .Outermost();
        body.TextContent = "";

        foreach (var element in kept)
        {
            body.AppendChild(element);
        }

        return kept.Count > 0;
    }
}
