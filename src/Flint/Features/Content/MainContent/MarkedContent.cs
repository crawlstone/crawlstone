using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.MainContent;

// What the page itself calls its content, the surest mark first; what stands in a menu or a banner is none
public static class MarkedContent
{
    private const int MaxCandidates = 8;

    public static MarkedPart? Of(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var boilerplate = Boilerplate.In(body, sizes, cancellationToken);
        var inFrame = InFrame(elements, element => boilerplate.Goes(element, sizes[body]));
        var free = elements
            .Where(element => !inFrame.Contains(element))
            .ToList();
        var all = Measured([body]);

        if (Best(free.Where(IsMain), MainContentRule.Main) is { } main) return main;

        // An article has its title above its `content`
        var named = Best(free.Where(IsNamed), MainContentRule.Named);
        var articles = free
            .Where(element => element.LocalName == "article")
            .Outermost();
        var written = Taken(Measured(articles), MainContentRule.Articles);

        return written is null || written.Text < named?.Text
            ? named
            : written;

        MarkedPart? Best(IEnumerable<IElement> candidates, MarkTrust trust) =>
            candidates
                .OrderByDescending(element => sizes[element])
                .Take(MaxCandidates)
                .Select(element => Taken(Measured([element]), trust))
                .FirstOrDefault(part => part is not null);

        MarkedPart? Taken(MarkedPart part, MarkTrust trust) =>
            MainContentRule.Takes(part, all, trust)
                ? part
                : null;

        MarkedPart Measured(IReadOnlyList<IElement> parts)
        {
            var kept = parts
                .Select(part => KeptOf(boilerplate, part, sizes, cancellationToken))
                .ToList();

            return new MarkedPart(parts, kept.Sum(part => part.Text), kept.Sum(part => part.Prose));
        }
    }

    private static bool IsMain(IElement element) =>
        element.LocalName == "main" || element.GetAttribute("role") == "main";

    private static bool IsNamed(IElement element) => element.Id == "content" || element.HasClass("content");

    // The elements that go, and all below them
    private static HashSet<IElement> InFrame(PageElements elements, Func<IElement, bool> goes)
    {
        var inFrame = new HashSet<IElement>();

        foreach (var element in elements)
        {
            if (inFrame.Contains(element.ParentElement!) || goes(element)) inFrame.Add(element);
        }

        return inFrame;
    }

    // Counted as Boilerplate.Strip would leave it, without a copy of the page for each candidate
    private static (int Text, int Prose) KeptOf(
        Boilerplate boilerplate, IElement part, TextSizes sizes, CancellationToken cancellationToken)
    {
        var (text, prose) = (sizes[part], boilerplate.ProseOf(part));
        var pending = new Stack<IElement>(part.Children);

        while (pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (boilerplate.Goes(next, sizes[part]))
            {
                text -= sizes[next];
                prose -= boilerplate.ProseOf(next);
                continue;
            }

            foreach (var child in next.Children)
            {
                pending.Push(child);
            }
        }

        return (text, prose);
    }
}
