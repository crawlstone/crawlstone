using System.Collections;
using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Dom;

/// <summary>
/// The elements of a page in document order, listed before anyone changes it; a walk stops with the token.
/// </summary>
public sealed class PageElements(IReadOnlyList<IElement> elements, CancellationToken cancellationToken)
    : IReadOnlyList<IElement>
{
    public int Count => elements.Count;

    public IElement this[int index] => elements[index];

    public IEnumerator<IElement> GetEnumerator()
    {
        foreach (var element in elements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return element;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
