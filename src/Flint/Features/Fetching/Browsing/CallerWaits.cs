namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// What the caller has yet to wait for: whether an element, which may come with the next page, and how long in all
/// besides, which nothing makes shorter.
/// </summary>
internal sealed record CallerWaits(bool HasSelector, TimeSpan Time)
{
    public static CallerWaits None { get; } = new(false, TimeSpan.Zero);

    /// <summary>All that a request asks for, before anything of it has begun.</summary>
    public static CallerWaits Of(FetchNeeds needs)
    {
        var actions = Of(needs.Actions);

        return new CallerWaits(
            HasSelector: needs.WaitSelector is not null || actions.HasSelector,
            Time: needs.Wait + actions.Time);
    }

    /// <summary>All that the actions ask for, before the first one has begun.</summary>
    public static CallerWaits Of(IEnumerable<PageAction> actions) =>
        new(
            HasSelector: actions.Any(action => ActionRunner.SelectorOf(action) is not null),
            Time: TimeOf(actions));

    /// <summary>What is left as an action begins: its own element, but not its own time, which runs from now on.</summary>
    public static CallerWaits From(IReadOnlyList<PageAction> actions, int index) =>
        Of(actions.Skip(index)) with
        {
            Time = TimeOf(actions.Skip(index + 1))
        };

    private static TimeSpan TimeOf(IEnumerable<PageAction> actions) =>
        TimeSpan.FromMilliseconds(actions.OfType<WaitAction>().Sum(wait => (long)(wait.Milliseconds ?? 0)));
}
