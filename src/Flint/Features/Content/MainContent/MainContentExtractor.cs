using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.MainContent;

// Replaces the body of a cleaned page with its main content
public static class MainContentExtractor
{
    // More than that is a page inside a heading, and no title to compare
    private const int LongestHeading = 2_000;

    public static void Extract(IDocument document, string? title, CancellationToken cancellationToken)
    {
        var body = document.Body!;
        var heading = body.QuerySelector("h1")?.Clone() as IElement;
        var parts = PartsOf(document.Body!, cancellationToken);
        if (parts is [var only] && only == body) return;

        body.TextContent = "";

        foreach (var part in parts)
        {
            // A candidate that is a body gives its children, or the content would hold a body of its own
            if (part.LocalName == "body")
                part.MoveChildrenTo(body);
            else
                body.AppendChild(part);
        }

        Restore(heading, body, title, cancellationToken);
    }

    private static IReadOnlyList<IElement> PartsOf(IElement body, CancellationToken cancellationToken)
    {
        var stripped = (IElement)body.Clone();
        Boilerplate.Strip(stripped, cancellationToken);
        var size = TextSizes.Of(stripped, cancellationToken)[stripped];

        if (MainContentRule.TakesBody(size, TextSizes.Of(body, cancellationToken)[body])) return [body];

        var (marked, text) = MarkedContent.Of(body, cancellationToken);
        return MainContentRule.TakesMarked(text, size)
            ? Stripped(marked, cancellationToken)
            : [stripped];
    }

    private static IReadOnlyList<IElement> Stripped(
        IReadOnlyList<IElement> parts, CancellationToken cancellationToken)
    {
        foreach (var part in parts)
        {
            Boilerplate.Strip(part, cancellationToken);
        }

        return parts;
    }

    // The page's first heading goes in front when the chosen part lost it and the title names it
    private static void Restore(IElement? heading, IElement body, string? title, CancellationToken cancellationToken)
    {
        var text = SpacedText.Of(heading?.TextContent);
        if (text.Length is 0 or > LongestHeading || !Matches(text, SpacedText.Of(title))) return;

        var isPresent = body
            .Elements(cancellationToken)
            .Where(element => element.LocalName is "h1" or "h2")
            .Any(IsTheHeading);
        if (!isPresent) body.Prepend(heading!);

        // "Basic routing" further down is not the heading "Routing"
        bool IsTheHeading(IElement present)
        {
            var other = SpacedText.StartOf(present, LongestHeading, cancellationToken);

            return present.LocalName == "h1"
                ? Matches(text, other)
                : text.Equals(other, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static bool Matches(string first, string second) =>
        first.Length > 0
        && second.Length > 0
        && (first.Contains(second, StringComparison.OrdinalIgnoreCase)
            || second.Contains(first, StringComparison.OrdinalIgnoreCase));
}
