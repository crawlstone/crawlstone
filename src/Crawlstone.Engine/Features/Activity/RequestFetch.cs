using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// How the page of a request was got; `Cache` is `hit`, `miss` or `bypass`. When no rung got it there are only the
/// attempts.
/// </summary>
public sealed record RequestFetch(
    int? StatusCode,
    FetchRung? Rung,
    string? Cache,
    IReadOnlyList<FetchAttempt> Attempts);
