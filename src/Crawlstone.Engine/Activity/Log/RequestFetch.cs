using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Activity.Log;

/// <summary>
/// How the page of a request was fetched.
/// When no rung got the page, only <c>Attempts</c> is set.
/// </summary>
/// <param name="StatusCode">The HTTP status code of the page.</param>
/// <param name="Rung">The rung that got the page.</param>
/// <param name="Cache"><c>hit</c>, <c>miss</c> or <c>bypass</c>.</param>
/// <param name="Attempts">The tries of the rungs, in order.</param>
public sealed record RequestFetch(
    int? StatusCode,
    FetchRung? Rung,
    string? Cache,
    IReadOnlyList<FetchAttempt> Attempts);
