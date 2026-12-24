using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Markdown;

// Spaces a reader sees and the converter does not: at a link's edges, and between neighbours a style sheet sets apart
public static class SpacingPreparation
{
    private const int ShortestWord = 3;

    private static readonly string[] Headings = ["h1", "h2", "h3", "h4", "h5", "h6"];

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var inCode = elements.Within("pre", "code");
        var inHeadings = elements.Within(Headings);
        var sizes = TextSizes.Of(body, cancellationToken);
        var edges = new TextEdges(elements);

        foreach (var parent in elements.Append(body))
        {
            if (parent.LocalName is "pre" or "code" || inCode.Contains(parent)) continue;

            var isHeading = Headings.Contains(parent.LocalName) || inHeadings.Contains(parent);
            Separate(parent, IsApart);

            bool IsApart(INode first, INode second) =>
                AreApart(first, second, edges) || (isHeading && IsWord(first) && IsWord(second));
        }

        // `<h4><span>amount</span><span>integer</span></h4>`
        bool IsWord(INode node) =>
            node is IElement { LocalName: "span" or "code" } element && sizes[element] >= ShortestWord;
    }

    // The children are put back all at once, since each one put between them would move those behind it
    private static void Separate(IElement parent, Func<INode, INode, bool> isApart)
    {
        var children = parent.ChildNodes.ToList();
        var spaced = new List<INode>(children.Count);
        INode? previous = null;

        foreach (var child in children)
        {
            if (previous is not null && isApart(previous, child)) spaced.Add(parent.Owner!.CreateTextNode(" "));

            spaced.Add(child);
            previous = child;
        }

        if (spaced.Count == children.Count) return;

        while (parent.LastChild is { } last)
        {
            parent.RemoveChild(last);
        }

        foreach (var child in spaced)
        {
            parent.AppendChild(child);
        }
    }

    private static bool AreApart(INode first, INode second, TextEdges edges)
    {
        var (end, start) = (edges.LastOf(first), edges.FirstOf(second));
        if (end is null || start is null) return false;

        return (IsLink(first) && char.IsWhiteSpace(end.Value) && !char.IsWhiteSpace(start.Value))
            || (IsLink(second) && char.IsWhiteSpace(start.Value) && !char.IsWhiteSpace(end.Value))
            || (IsLink(first) && IsLink(second))
            || (IsStyled(first) && IsStyled(second) && IsNewWord(end.Value, start.Value));
    }

    // `<span class="step">1</span><span class="text">Choose`
    private static bool IsNewWord(char end, char start) =>
        (char.IsUpper(start) && (char.IsLower(end) || char.IsDigit(end)))
        || (char.IsDigit(start) && char.IsLower(end));

    private static bool IsLink(INode node) => node is IElement { LocalName: "a" };

    private static bool IsStyled(INode node) =>
        node is IElement { LocalName: "span" or "a" or "strong" or "b" or "em" or "i" or "time" } element
        && element.HasAttribute("class");
}
