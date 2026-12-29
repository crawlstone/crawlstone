using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;

namespace Crawlstone.Engine.Content.Cleanup;

/// <summary>
/// Cuts out what a caller excludes, then keeps only what they include, in document order.
/// </summary>
public static class SelectorFilter
{
    // They stand on lines of their own already
    private static readonly HashSet<string> Blocks =
    [
        "article", "aside", "blockquote", "dd", "details", "div", "dl", "dt", "figure", "footer", "h1", "h2", "h3",
        "h4", "h5", "h6", "header", "hr", "li", "main", "nav", "ol", "p", "pre", "section", "table", "ul"
    ];

    // They mean nothing outside a table
    private static readonly HashSet<string> Rows = ["tr", "tbody", "thead", "tfoot"];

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

        IElement? table = null;
        IElement? origin = null;

        foreach (var element in kept)
        {
            if (!Rows.Contains(element.LocalName))
            {
                table = null;
                body.AppendChild(Blocks.Contains(element.LocalName) ? element : LineOf(element));
                continue;
            }

            // Rows of one table stay in one
            var parent = element.ParentElement;
            if (table is null || parent != origin) table = body.AppendElement(body.Owner!.CreateElement("table"));

            origin = parent;
            table.AppendChild(element);
        }

        return kept.Count > 0;
    }

    // Two matches from different places have nothing between them, so their words would run into each other
    private static IElement LineOf(IElement element)
    {
        var line = element.Owner!.CreateElement("div");
        line.AppendChild(element);
        return line;
    }
}
