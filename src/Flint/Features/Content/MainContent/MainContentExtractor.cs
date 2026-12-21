using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.MainContent;

// Replaces the body of a cleaned page with its main content
public static class MainContentExtractor
{
    public static void Extract(IDocument document, Uri baseUrl, string? title, CancellationToken cancellationToken)
    {
        var body = document.Body!;
        var heading = body.QuerySelector("h1")?.Clone() as IElement;
        var parts = PartsOf(document, baseUrl, cancellationToken);
        if (parts is [var only] && only == body) return;

        body.TextContent = "";

        foreach (var part in parts)
        {
            body.AppendChild(document.Import(part));
        }

        Restore(heading, body, title);
    }

    private static IReadOnlyList<IElement> PartsOf(
        IDocument document, Uri baseUrl, CancellationToken cancellationToken)
    {
        var body = document.Body!;
        var stripped = (IElement)body.Clone();
        Boilerplate.Strip(stripped, cancellationToken);
        var shape = ContentShapes.Of(stripped, cancellationToken);

        if (MainContentRule.TakesBody(shape.Text, TextSizes.Of(body, cancellationToken)[body])) return [body];

        var (marked, text) = MarkedContent.Of(body, cancellationToken);
        if (MainContentRule.TakesMarked(text, shape.Text)) return marked;

        return ReadableContent.Of(document, baseUrl, cancellationToken) is { } readable
            && MainContentRule.TakesReadable(
                readable.IsReadable, ContentShapes.Of(readable.Body, cancellationToken), shape)
                ? [readable.Body]
                : [stripped];
    }

    // The page's first heading goes in front when the chosen part lost it and the title names it
    private static void Restore(IElement? heading, IElement body, string? title)
    {
        var text = Spaced(heading?.TextContent);
        if (text.Length == 0 || !Matches(text, Spaced(title))) return;
        if (body.QuerySelectorAll("h1,h2").Any(present => Matches(text, Spaced(present.TextContent)))) return;

        body.Prepend(heading!);
    }

    private static bool Matches(string first, string second) =>
        first.Length > 0
        && second.Length > 0
        && (first.Contains(second, StringComparison.OrdinalIgnoreCase)
            || second.Contains(first, StringComparison.OrdinalIgnoreCase));

    private static string Spaced(string? text) =>
        string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
