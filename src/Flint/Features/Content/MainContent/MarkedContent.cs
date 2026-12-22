using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.MainContent;

// What the page itself calls its content: the largest of its marked elements, or all its top-level articles
public static class MarkedContent
{
    private const string Marks = "main, [role='main'], #content, .content";

    private const int MaxCandidates = 8;

    /// <summary>The elements as they stand in the page, and their text without its boilerplate.</summary>
    public static (IReadOnlyList<IElement> Parts, int Text) Of(IElement body, CancellationToken cancellationToken)
    {
        var sizes = TextSizes.Of(body, cancellationToken);
        var boilerplate = Boilerplate.In(body, cancellationToken);
        var articles = body
            .QuerySelectorAll("article")
            .Outermost();

        return body
            .QuerySelectorAll(Marks)
            .OrderByDescending(element => sizes[element])
            .Take(MaxCandidates)
            .Select(element => (IReadOnlyList<IElement>)[element])
            .Append(articles)
            .Select(parts => (parts, parts.Sum(part => TextBeside(boilerplate, part, sizes, cancellationToken))))
            .MaxBy(candidate => candidate.Item2);
    }

    // Counted as Boilerplate.Strip would leave it, without a copy of the page for each candidate
    private static int TextBeside(
        IReadOnlySet<IElement> boilerplate, IElement part, TextSizes sizes, CancellationToken cancellationToken)
    {
        var half = sizes[part] / 2;
        var text = sizes[part];
        var pending = new Stack<IElement>(part.Children);

        while (pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (boilerplate.Contains(next) && sizes[next] <= half)
            {
                text -= sizes[next];
                continue;
            }

            foreach (var child in next.Children)
            {
                pending.Push(child);
            }
        }

        return text;
    }
}
