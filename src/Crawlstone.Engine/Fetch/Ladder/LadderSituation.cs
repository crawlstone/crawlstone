using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Fetch.Ladder;

// HasProxy speaks of a proxy not yet tried for this page
internal sealed record LadderSituation(FetchRequest Request, bool HasBrowser, bool HasProxy)
{
    public FetchRung? Remembered { get; init; }

    public TimeSpan Remaining { get; init; } = TimeSpan.MaxValue;

    public IReadOnlyList<LadderStep> Steps { get; init; } = [];
}
