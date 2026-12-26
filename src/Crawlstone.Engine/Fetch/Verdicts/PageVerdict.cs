using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Fetch.Verdicts;

internal sealed record PageVerdict(PageState State, string? Reason = null)
{
    public static PageVerdict Ok { get; } = new(PageState.Ok);

    // A page that waits for its script brought no content either
    public AttemptOutcome Outcome =>
        State switch
        {
            PageState.Ok => AttemptOutcome.Ok,
            PageState.Blocked => AttemptOutcome.Blocked,
            PageState.Empty or PageState.NeedsScript => AttemptOutcome.Empty,
            PageState.MayNeedScript or PageState.Unfinished => AttemptOutcome.Empty,
            _ => throw new InvalidOperationException($"No outcome for {State}")
        };
}
