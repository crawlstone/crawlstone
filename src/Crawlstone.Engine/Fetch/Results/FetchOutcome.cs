using Crawlstone.Engine.Fetch.Ladder;

namespace Crawlstone.Engine.Fetch.Results;

/// <summary>
/// The best page the fetch got, and every attempt that led to it.
/// </summary>
/// <param name="Page">The page.</param>
/// <param name="Rung">The way of fetching, such as plain HTTP or a browser, that got <paramref name="Page"/>.</param>
/// <param name="Attempts">Every attempt in order, each with how its page was judged.</param>
public sealed record FetchOutcome(
    FetchedPage Page,
    FetchRung Rung,
    IReadOnlyList<FetchAttempt> Attempts)
{
    /// <summary>
    /// What the caller should know although the fetch succeeded.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>
    /// The warnings that also hold for a later reader of the page, one who gets no screenshot.
    /// </summary>
    public IReadOnlyList<string> ContentWarnings { get; init; } = [];

    /// <summary>
    /// Whether the attempt that brought the page was judged fine.
    /// </summary>
    public bool HasPage => Attempts.Any(attempt => attempt.Rung == Rung && attempt.Outcome is AttemptOutcome.Ok);
}
