using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.MainContent;

// What the page itself calls its content: the largest of its marked elements, or all its top-level articles
public static class MarkedContent
{
    private const string Marks = "main, [role='main'], #content, .content";

    private const int MaxCandidates = 8;

    public static (IReadOnlyList<IElement> Parts, int Text) Of(IElement body, CancellationToken cancellationToken)
    {
        var sizes = TextSizes.Of(body, cancellationToken);
        var articles = body
            .QuerySelectorAll("article")
            .Where(article => article.ParentElement?.Closest("article") is null)
            .ToList();

        return body
            .QuerySelectorAll(Marks)
            .OrderByDescending(element => sizes[element])
            .Take(MaxCandidates)
            .Select(element => (IReadOnlyList<IElement>)[element])
            .Append(articles)
            .Select(parts => Stripped(parts, cancellationToken))
            .MaxBy(candidate => candidate.Text);
    }

    // Copies, so what is stripped here stays for the other candidates
    private static (IReadOnlyList<IElement> Parts, int Text) Stripped(
        IReadOnlyList<IElement> parts, CancellationToken cancellationToken)
    {
        var copies = parts.Select(part => (IElement)part.Clone()).ToList();
        var text = 0;

        foreach (var copy in copies)
        {
            Boilerplate.Strip(copy, cancellationToken);
            text += TextSizes.Of(copy, cancellationToken)[copy];
        }

        return (copies, text);
    }
}
