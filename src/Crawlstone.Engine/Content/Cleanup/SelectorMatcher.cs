using AngleSharp.Dom;

namespace Crawlstone.Engine.Content.Cleanup;

/// <summary>
/// Matches a caller's selectors in one walk over the tree.
/// </summary>
public static class SelectorMatcher
{
    public static IReadOnlyList<IElement> Select(
        IElement root, IEnumerable<string> selectors, CancellationToken cancellationToken) =>
        Select(root, selectors, new SelectorTally(), cancellationToken);

    // Each element carries which steps it and its ancestors have met
    public static IReadOnlyList<IElement> Select(
        IElement root, IEnumerable<string> selectors, SelectorTally tally, CancellationToken cancellationToken)
    {
        var chains = selectors.SelectMany(SelectorParser.Parse).ToList();
        if (chains.Count == 0) return [];

        var work = new SelectorWork(chains, root, tally, cancellationToken);
        var found = new List<IElement>();
        var pending = new Stack<(IElement Element, int[] Met, SelectorContext Context)>();
        var none = new int[chains.Count];
        var outside = new SelectorContext(Parent: none, Above: none, Previous: none, Earlier: none);
        pending.Push((root, Meet(root, chains, outside), outside));

        while (pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsSelected(next.Met, chains)) found.Add(next.Element);

            var context = new SelectorContext(
                Parent: next.Met,
                Above: Union(next.Context.Above, next.Met),
                Previous: none,
                Earlier: none);
            var neighbours = next.Element.ChildElementCount;
            var children = new List<(IElement, int[], SelectorContext)>();

            foreach (var child in next.Element.Children)
            {
                cancellationToken.ThrowIfCancellationRequested();
                work.Take(child, neighbours);
                var met = Meet(child, chains, context);
                children.Add((child, met, context));
                context = context with
                {
                    Previous = met,
                    Earlier = Union(context.Earlier, met)
                };
            }

            // Last first, so the walk keeps document order
            for (var index = children.Count - 1; index >= 0; index--)
            {
                pending.Push(children[index]);
            }
        }

        return found;
    }

    private static int[] Meet(
        IElement element, IReadOnlyList<IReadOnlyList<SelectorStep>> chains, SelectorContext context)
    {
        var met = new int[chains.Count];

        for (var chain = 0; chain < chains.Count; chain++)
        {
            for (var step = 0; step < chains[chain].Count; step++)
            {
                var before = chains[chain][step].Combinator switch
                {
                    '>' => context.Parent[chain],
                    '+' => context.Previous[chain],
                    '~' => context.Earlier[chain],
                    _ => context.Above[chain]
                };
                var reachable = step == 0 || (before & (1 << (step - 1))) != 0;
                if (reachable && chains[chain][step].Compound.Match(element, null)) met[chain] |= 1 << step;
            }
        }

        return met;
    }

    private static bool IsSelected(int[] met, IReadOnlyList<IReadOnlyList<SelectorStep>> chains) =>
        Enumerable.Range(0, chains.Count).Any(chain => (met[chain] & (1 << (chains[chain].Count - 1))) != 0);

    private static int[] Union(int[] first, int[] second) =>
        [.. first.Select((mask, index) => mask | second[index])];
}
