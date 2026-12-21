using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// Every level indents every line below it, so lists nested past a dozen levels join their parent
public static class ListPreparation
{
    private const int MaxLevels = 12;

    public static void Prepare(IElement body, CancellationToken cancellationToken)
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
