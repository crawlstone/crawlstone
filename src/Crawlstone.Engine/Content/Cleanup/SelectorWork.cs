using System.Text.RegularExpressions;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Content.Cleanup;

/// <summary>
/// Counts what the selectors of one request cost on a page, and throws once it is too much.
/// The cost is counted, so the answer does not depend on how busy the machine is.
/// </summary>
public sealed partial class SelectorWork(
    IReadOnlyList<IReadOnlyList<SelectorStep>> chains, IElement root, SelectorTally tally,
    CancellationToken cancellationToken)
{
    /// <summary>
    /// Most elements looked at before the selectors are refused.
    /// </summary>
    // About two seconds: 14,000 neighbours of one kind with `:nth-of-type()`
    public const long Max = 200_000_000;

    // To try one compound selector on an element, next to a look at one of its neighbours
    private const int PerMatch = 10;

    // AngleSharp counts through the neighbours of an element for these, and through all children of its parent for each
    [GeneratedRegex("""-of-type|column\(|child\([^)]* of """, RegexOptions.IgnoreCase)]
    private static partial Regex Search();

    private readonly long _perElement = PerMatch * (long)chains.Sum(chain => chain.Count);

    private readonly List<(string? Tag, int Searches)> _searching =
    [
        .. chains
            .SelectMany(chain => chain)
            .Select(step => (TagOf(step.Compound.Text), Search().Count(step.Compound.Text)))
            .Where(step => step.Item2 > 0)
    ];

    // `:contains()` reads the text below each element
    private readonly int _readings = chains
        .SelectMany(chain => chain)
        .Sum(step => Reading().Count(step.Compound.Text));

    private TextSizes? _sizes;

    /// <summary>
    /// Counts what an element beside this many others costs; throws once the page costs too much.
    /// </summary>
    public void Take(IElement element, int neighbours)
    {
        tally.Taken += _perElement;

        foreach (var (tag, searches) in _searching)
        {
            if (tag is null || tag == element.LocalName) tally.Taken += searches * (long)neighbours;
        }

        if (_readings > 0)
        {
            _sizes ??= TextSizes.Of(root, cancellationToken);
            tally.Taken += (long)_readings * _sizes[element];
        }

        if (tally.Taken > Max)
            throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.TooLarge, "The page is too large for these selectors."));
    }

    // Tried first, so an element of another tag costs no search
    private static string? TagOf(string compound)
    {
        var tag = LeadingTag().Match(compound).Value;
        return tag.Length > 0 ? tag.ToLowerInvariant() : null;
    }

    [GeneratedRegex("""contains\(""", RegexOptions.IgnoreCase)]
    private static partial Regex Reading();

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9-]*")]
    private static partial Regex LeadingTag();
}
