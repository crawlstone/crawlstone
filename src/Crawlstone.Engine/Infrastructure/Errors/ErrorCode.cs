namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// What went wrong; <see cref="ErrorCatalog"/> holds each code's wire name and statuses.
/// </summary>
public enum ErrorCode
{
    InvalidRequest,
    Unauthorized,
    Forbidden,
    /// <summary>
    /// The host refuses the work until it is paid for.
    /// </summary>
    PaymentRequired,
    MethodNotAllowed,
    /// <summary>
    /// The URL leads to an address that Crawlstone refuses to fetch.
    /// </summary>
    BlockedAddress,
    RobotsDenied,
    NotFound,
    /// <summary>
    /// The endpoint existed at Firecrawl once and has a successor.
    /// </summary>
    Gone,
    /// <summary>
    /// Only a cached result was asked for, and there is none.
    /// </summary>
    NotCached,

    /// <summary>
    /// The caller forbade every request to the site, and the page is not in the cache.
    /// </summary>
    LockdownMiss,
    /// <summary>
    /// The idempotency key was used for another request.
    /// </summary>
    IdempotencyConflict,
    /// <summary>
    /// The state of a thing doesn't allow this anymore.
    /// </summary>
    Conflict,
    Timeout,
    TooLarge,
    Unprocessable,
    /// <summary>
    /// The caller sent a file of a type Crawlstone does not read.
    /// </summary>
    UnsupportedFile,
    RateLimited,
    DnsFailed,
    ConnectionFailed,
    TlsFailed,
    LlmUnavailable,
    SearchUnavailable,
    /// <summary>
    /// Crawlstone is restarting.
    /// </summary>
    Unavailable,
    Internal
}
