using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.MainContent;

/// <summary>
/// How much of the text of each element is links: a menu is little else.
/// </summary>
public sealed class LinkedText
{
    private readonly TextSizes _sizes;

    private readonly Dictionary<IElement, int> _linked = [];

    /// <summary>
    /// The elements are all below one root, in document order, with their sizes.
    /// </summary>
    public LinkedText(PageElements elements, TextSizes sizes)
    {
        _sizes = sizes;

        // Last first, so every child has given its part before its parent does
        for (var index = elements.Count - 1; index >= 0; index--)
        {
            var element = elements[index];
            var linked = element.LocalName == "a" ? sizes[element] : _linked.GetValueOrDefault(element);
            if (linked == 0 || element.ParentElement is not { } parent) continue;

            _linked[parent] = _linked.GetValueOrDefault(parent) + linked;
        }
    }

    /// <summary>
    /// The text of an element that is no link.
    /// </summary>
    public int BesideLinksIn(IElement element) =>
        element.LocalName == "a"
            ? 0
            : _sizes[element] - _linked.GetValueOrDefault(element);

    public double ShareOf(IElement element) =>
        _linked.GetValueOrDefault(element) / (double)Math.Max(1, _sizes[element]);
}
