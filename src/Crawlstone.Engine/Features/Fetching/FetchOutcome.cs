namespace Crawlstone.Engine.Features.Fetching;

/// <summary>The best page the rungs got and every attempt in order, each with how its page was judged.</summary>
public sealed record FetchOutcome(
    FetchedPage Page,
    FetchRung Rung,
    IReadOnlyList<FetchAttempt> Attempts)
{
    /// <summary>What the caller should know although the fetch succeeded.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>Those of the warnings that hold for whoever reads the page again, without its picture.</summary>
    public IReadOnlyList<string> ContentWarnings { get; init; } = [];

    /// <summary>Whether the attempt that brought the page was judged fine.</summary>
    public bool HasPage => Attempts.Any(attempt => attempt.Rung == Rung && attempt.Outcome is AttemptOutcome.Ok);
}
