using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// Every level indents every line below it, so lists nested past a dozen levels join their parent
public static class ListPreparation
{
    private const int MaxLevels = 12;

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        DropEmptyItems(body, cancellationToken);
        MoveIntoItems(body, cancellationToken);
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
