using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Fetch.Browsing;

// What the caller has yet to wait for: an element, which may come with the next page, and time nothing shortens
internal sealed record CallerWaits(bool HasSelector, TimeSpan Time)
{
    public static CallerWaits None { get; } = new(false, TimeSpan.Zero);

    // What a request asks for before its actions
    public static CallerWaits Of(FetchNeeds needs) =>
        new(
            HasSelector: needs.WaitSelector is not null,
            Time: needs.Wait);

    // All that the actions ask for, before the first one has begun
    public static CallerWaits Of(IEnumerable<PageAction> actions) =>
        new(
            HasSelector: actions.Any(action => ActionRunner.SelectorOf(action) is not null),
            Time: TimeOf(actions));

    // What is left as an action begins: its own element, but not its own time, which runs now
    public static CallerWaits From(IReadOnlyList<PageAction> actions, int index) =>
        Of(actions.Skip(index)) with
        {
            Time = TimeOf(actions.Skip(index + 1))
        };

    private static TimeSpan TimeOf(IEnumerable<PageAction> actions) =>
        TimeSpan.FromMilliseconds(actions.OfType<WaitAction>().Sum(wait => (long)(wait.Milliseconds ?? 0)));
}
