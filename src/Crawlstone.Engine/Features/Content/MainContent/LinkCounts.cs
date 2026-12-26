using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.MainContent;

/// <summary>
/// How many links stand below each element, those of lists inside it not counted.
/// </summary>
public sealed class LinkCounts
{
    private readonly Dictionary<IElement, int> _counts = [];

    /// <summary>
    /// The elements come in document order.
    /// </summary>
    public LinkCounts(PageElements elements, Func<IElement, bool> isList)
    {
        // Last first, so every child has given its count before its parent does
        for (var index = elements.Count - 1; index >= 0; index--)
        {
            var element = elements[index];
            var count = element.LocalName == "a" ? 1 : this[element];
            // Links of a list stay in it: a box around a sidebar is no sidebar
            if (count == 0 || isList(element) || element.ParentElement is not { } parent) continue;

            _counts[parent] = this[parent] + count;
        }
    }

    public int this[IElement element] => _counts.GetValueOrDefault(element);
}
