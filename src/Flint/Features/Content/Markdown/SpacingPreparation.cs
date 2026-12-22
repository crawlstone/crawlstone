using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// Spaces a reader sees and the markup hides: at the edges of a link, whose text is trimmed, and between neighbours
// that only a style sheet sets apart
public static class SpacingPreparation
{
    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var inCode = elements.Within("pre", "code");
        var edges = new TextEdges(elements);

        foreach (var parent in elements.Append(body))
        {
            if (parent.LocalName is "pre" or "code" || inCode.Contains(parent)) continue;

            Separate(parent, edges);
        }
    }

    // The children are put back all at once, since each one put between them would move those behind it
    private static void Separate(IElement parent, TextEdges edges)
    {
        var children = parent.ChildNodes.ToList();
        var spaced = new List<INode>(children.Count);
        INode? previous = null;

        foreach (var child in children)
        {
            if (previous is not null && IsApart(previous, child, edges)) spaced.Add(parent.Owner!.CreateTextNode(" "));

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

    private static bool IsApart(INode first, INode second, TextEdges edges)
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
        char.IsUpper(start) && (char.IsLower(end) || char.IsDigit(end));

    private static bool IsLink(INode node) => node is IElement { LocalName: "a" };

    private static bool IsStyled(INode node) =>
        node is IElement { LocalName: "span" or "a" or "strong" or "b" or "em" or "i" or "time" } element
        && element.HasAttribute("class");
}
