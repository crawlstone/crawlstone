using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Dom;

/// <summary>
/// The number of visible characters below each element.
/// </summary>
public sealed class TextSizes
{
    private readonly Dictionary<IElement, int> _sizes;

    private TextSizes(Dictionary<IElement, int> sizes) => _sizes = sizes;

    public int this[IElement element] => _sizes.GetValueOrDefault(element);

    public static TextSizes Of(IElement root, CancellationToken cancellationToken)
    {
        var elements = root.Elements(cancellationToken);
        var sizes = new Dictionary<IElement, int>(elements.Count + 1);

        // Last first, so every child is counted before its parent
        for (var index = elements.Count - 1; index >= 0; index--)
        {
            sizes[elements[index]] = SizeOf(elements[index], sizes);
        }

        sizes[root] = SizeOf(root, sizes);
        return new TextSizes(sizes);
    }

    public static int Visible(string text) => text.Count(character => !char.IsWhiteSpace(character));

    private static int SizeOf(IElement element, Dictionary<IElement, int> sizes)
    {
        if (element.LocalName is "script" or "style" or "template") return 0;

        var size = 0;

        foreach (var child in element.ChildNodes)
        {
            size += child switch
            {
                IText text => Visible(text.Data),
                IElement nested => sizes.GetValueOrDefault(nested),
                _ => 0
            };
        }

        return size;
    }
}
