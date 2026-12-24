namespace Crawlstone.Engine.Features.Fetching.Ladder;

/// <summary>All that decides which rung is next. `HasProxy` speaks of one that was not tried for this page.</summary>
internal sealed record LadderSituation(FetchRequest Request, bool HasBrowser, bool HasProxy)
{
    public FetchRung? Remembered { get; init; }

    public TimeSpan Remaining { get; init; } = TimeSpan.MaxValue;

    public IReadOnlyList<LadderStep> Steps { get; init; } = [];
}
