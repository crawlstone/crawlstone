using AngleSharp.Dom;

namespace Flint.Features.Content.Cleaning;

// What a caller cuts out, then what alone they want: every match of any include, in document order
public static class SelectorFilter
{
    public static void Exclude(IElement body, IReadOnlyList<string> selectors, CancellationToken cancellationToken)
    {
        foreach (var element in SelectorMatcher.Select(body.Owner!.DocumentElement, selectors, cancellationToken))
        {
            if (element != body && element != body.Owner!.DocumentElement) element.Remove();
        }
    }

    /// <summary>Keeps only the matches in the body; false when there is none, which leaves it empty.</summary>
    public static bool Include(IElement body, IReadOnlyList<string> selectors, CancellationToken cancellationToken)
    {
        var matches = SelectorMatcher.Select(body.Owner!.DocumentElement, selectors, cancellationToken);
        if (matches.Contains(body) || matches.Contains(body.Owner!.DocumentElement)) return true;

        var taken = new HashSet<IElement>();
        var kept = new List<IElement>();

        // Document order lists a parent first, whose children then come with it
        foreach (var match in matches.Where(body.Contains))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (match.ParentElement is { } parent && taken.Contains(parent)) taken.Add(match);
            else if (taken.Add(match)) kept.Add(match);
        }

        body.TextContent = "";

        foreach (var element in kept)
        {
            body.AppendChild(element);
        }

        return kept.Count > 0;
    }
}
