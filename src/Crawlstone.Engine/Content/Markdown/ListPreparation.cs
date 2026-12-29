using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Prepares lists for Markdown.
/// </summary>
public static class ListPreparation
{
    // Every level indents every line below it, so lists nested past a dozen levels join their parent
    private const int MaxLevels = 12;

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        DropEmptyItems(body, cancellationToken);
        MoveIntoItems(body, cancellationToken);
        WrapLooseContent(body, cancellationToken);
        DropWrittenNumbers(body, cancellationToken);
        JoinDeepLevels(body, cancellationToken);
    }

    // Items that held a control or a decoration; those of a numbered list count
    private static void DropEmptyItems(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var shown = Descendants.Of(elements.Where(element => element.LocalName is "img" or "input"));

        foreach (var list in elements.Where(element => element.LocalName is "ul" or "ol"))
        {
            if (IsEmpty(list)) list.Remove();
        }

        foreach (var item in elements.Where(element => element.LocalName == "li"))
        {
            if (item.ParentElement?.LocalName == "ul" && IsEmpty(item)) item.Remove();
        }

        bool IsEmpty(IElement element) => sizes[element] == 0 && !shown.AnyIn(element);
    }

    // `<ol><li>…</li><ol>` belongs to the item before it, or is the list itself when there is none
    private static void MoveIntoItems(IElement body, CancellationToken cancellationToken)
    {
        var items = new Dictionary<IElement, IElement>();

        foreach (var element in body.Elements(cancellationToken))
        {
            if (element.ParentElement is not { LocalName: "ul" or "ol" } list) continue;

            if (element.LocalName == "li")
                items[list] = element;
            else if (element.LocalName is not ("ul" or "ol"))
                continue;
            else if (items.TryGetValue(list, out var item))
                item.AppendChild(element);
            else
                element.Unwrap();
        }
    }

    // `<td><ul>Words`, which old pages indent with: in a cell the converter reads the items alone
    private static void WrapLooseContent(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var inCells = elements.Within("td", "th");

        foreach (var list in elements.Where(element => element.LocalName is "ul" or "ol" && inCells.Contains(element)))
        {
            IElement? item = null;

            foreach (var child in list.ChildNodes.ToList())
            {
                if (child is IElement { LocalName: "li" })
                {
                    item = null;
                    continue;
                }

                if (item is null && string.IsNullOrWhiteSpace(child.TextContent)) continue;

                item ??= (IElement)list.InsertBefore(list.Owner!.CreateElement("li"), child);
                item.AppendChild(child);
            }
        }
    }

    // `<ol><li><b>1.</b> Measure`: the list counts by itself
    private static void DropWrittenNumbers(IElement body, CancellationToken cancellationToken)
    {
        var numbers = new Dictionary<IElement, int>();

        foreach (var item in body.Elements(cancellationToken).Where(element => element.LocalName == "li"))
        {
            if (item.ParentElement is not { LocalName: "ol" } list) continue;

            var number = numbers.GetValueOrDefault(list, FirstOf(list));
            numbers[list] = number + 1;

            var first = item
                .Nodes(cancellationToken)
                .OfType<IText>()
                .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text.Data));
            if (first?.ParentElement is not { LocalName: not "a" } holder || holder == item) continue;

            if (first.Data.AsSpan().Trim().SequenceEqual($"{number}.")) Drop(first, item);
        }
    }

    // With the boxes around it that hold nothing else
    private static void Drop(INode number, IElement item)
    {
        var box = number;

        while (box.ParentElement is { } parent && parent != item && IsAllOf(box, parent))
        {
            box = parent;
        }

        box.Parent!.RemoveChild(box);
    }

    private static bool IsAllOf(INode node, IElement parent) =>
        parent.ChildNodes.All(child => child == node || string.IsNullOrWhiteSpace(child.TextContent));

    private static int FirstOf(IElement list) =>
        int.TryParse(list.GetAttribute("start"), out var start) ? start : 1;

    private static void JoinDeepLevels(IElement body, CancellationToken cancellationToken)
    {
        var deep = body
            .Elements(cancellationToken)
            .Where(element => IsNesting(element) && LevelOf(element) > MaxLevels)
            .ToList();

        // Innermost first, so a level is measured with its parents still in place
        foreach (var element in Enumerable.Reverse(deep))
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var item in element.Children.Where(child => child.LocalName == "li").ToList())
            {
                item.Rename("div");
            }

            element.Rename("div");
        }
    }

    private static bool IsNesting(IElement element) => element.LocalName is "ul" or "ol" or "blockquote";

    private static int LevelOf(IElement element)
    {
        var level = 0;

        for (var next = element; next is not null; next = next.ParentElement)
        {
            if (IsNesting(next)) level++;
        }

        return level;
    }
}
