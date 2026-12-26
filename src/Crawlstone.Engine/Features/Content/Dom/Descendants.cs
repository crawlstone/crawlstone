using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Dom;

/// <summary>
/// Tells which elements hold a match below them.
/// </summary>
public sealed class Descendants
{
    // Found once upwards from the matches, never by a search from each element
    private readonly Dictionary<IElement, IElement> _first = [];

    private Descendants()
    {
    }

    /// <summary>
    /// The matches come in document order.
    /// </summary>
    public static Descendants Of(IEnumerable<IElement> matches)
    {
        var descendants = new Descendants();

        foreach (var match in matches)
        {
            var above = match.ParentElement;

            while (above is not null && descendants._first.TryAdd(above, match))
            {
                above = above.ParentElement;
            }
        }

        return descendants;
    }

    public bool AnyIn(IElement element) => _first.ContainsKey(element);

    public IElement? FirstIn(IElement element) => _first.GetValueOrDefault(element);
}
