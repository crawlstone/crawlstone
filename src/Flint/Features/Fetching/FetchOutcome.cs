namespace Flint.Features.Fetching;

/// <summary>The best page the rungs got and every attempt in order, each with how its page was judged.</summary>
public sealed record FetchOutcome(
    FetchedPage Page,
    FetchRung Rung,
    IReadOnlyList<FetchAttempt> Attempts);
