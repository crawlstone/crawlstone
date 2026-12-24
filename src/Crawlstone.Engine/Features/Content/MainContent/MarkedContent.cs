using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.MainContent;

// What the page itself calls its content, the surest mark first; what stands in a menu or a banner is none
public static class MarkedContent
{
    private const int MaxCandidates = 8;

    public static MarkedPart? Of(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sizes = TextSizes.Of(body, cancellationToken);
        var boilerplate = Boilerplate.In(body, sizes, cancellationToken);
        var inFrame = InFrame(elements, element => boilerplate.Goes(element, body));
        var free = elements
            .Where(element => !inFrame.Contains(element) && !boilerplate.IsInHead(element))
            .ToList();
        var all = Measured([body]);

        var mains = free
            .Where(element => IsMain(element) && sizes[element] > 0)
            .ToList();
        if (Best(mains, MainContentRule.Main) is { } main) return ArticleAround(main.Elements[0]) ?? main;

        // A `content` beside a `<main>` is that of some box, one around it may hold what the main lacks
        var aroundMain = Descendants.Of(mains);
        var named = Best(
            free.Where(element => IsNamed(element) && (mains.Count == 0 || aroundMain.AnyIn(element))),
            MainContentRule.Named);

        // An article has its title above its `content`
        var articles = free
            .Where(element => element.LocalName == "article")
            .Outermost();
        var written = mains.Count == 0
            ? Taken(Measured(articles), MainContentRule.Articles)
            : null;

        return written is null || written.Text < named?.Text
            ? named
            : written;

        // `<article><header><h1>…</header><main>`: the title is the article's
        MarkedPart? ArticleAround(IElement main) =>
            main.Closest("article") is { } article && article != main && !inFrame.Contains(article)
                ? Measured([article])
                : null;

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
                .Select(part => KeptOf(boilerplate, part, body, sizes, cancellationToken))
                .ToList();

            return new MarkedPart(
                parts,
                kept.Sum(part => part.Text),
                kept.Sum(part => part.Prose),
                kept.Sum(part => part.Unlinked),
                kept.Sum(part => part.Headlines));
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

    // Without what goes from the page, so that a part and the page differ only in what stands beside the part
    private static (int Text, int Prose, int Unlinked, int Headlines) KeptOf(
        Boilerplate boilerplate, IElement part, IElement body, TextSizes sizes, CancellationToken cancellationToken)
    {
        var (text, prose, unlinked) = (sizes[part], boilerplate.ProseOf(part), boilerplate.BesideLinksIn(part));
        var headlines = 0;
        var pending = new Stack<IElement>(part.Children);

        while (pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (boilerplate.Goes(next, body))
            {
                text -= sizes[next];
                prose -= boilerplate.ProseOf(next);
                unlinked -= boilerplate.BesideLinksIn(next);
                continue;
            }

            if (boilerplate.IsHeadline(next)) headlines++;

            foreach (var child in next.Children)
            {
                pending.Push(child);
            }
        }

        return (text, prose, unlinked, headlines);
    }
}
