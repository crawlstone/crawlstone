using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Dom;

/// <summary>
/// The first and the last character of the text of each element, spaces included.
/// </summary>
public sealed class TextEdges
{
    private readonly Dictionary<IElement, (char First, char Last)> _edges = [];

    /// <summary>
    /// The elements come in document order.
    /// </summary>
    public TextEdges(PageElements elements)
    {
        // Last first, so every child is known before its parent
        for (var index = elements.Count - 1; index >= 0; index--)
        {
            Add(elements[index]);
        }
    }

    public char? FirstOf(INode node) =>
        node switch
        {
            IText { Data: [var first, ..] } => first,

            IElement element when _edges.TryGetValue(element, out var edges) => edges.First,

            _ => null
        };

    public char? LastOf(INode node) =>
        node switch
        {
            IText { Data: [.., var last] } => last,

            IElement element when _edges.TryGetValue(element, out var edges) => edges.Last,

            _ => null
        };

    private void Add(IElement element)
    {
        char? first = null;
        char? last = null;

        foreach (var child in element.ChildNodes)
        {
            first ??= FirstOf(child);
            last = LastOf(child) ?? last;
        }

        if (first is { } start && last is { } end) _edges[element] = (start, end);
    }
}
