namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// What went wrong; <see cref="ErrorCatalog"/> holds each code's wire name and statuses.
/// </summary>
public enum ErrorCode
{
    InvalidRequest,
    Unauthorized,
    Forbidden,
    MethodNotAllowed,
    /// <summary>
    /// The URL leads to an address that Crawlstone refuses to fetch.
    /// </summary>
    BlockedAddress,
    RobotsDenied,
    NotFound,
    /// <summary>
    /// Only a cached result was asked for, and there is none.
    /// </summary>
    NotCached,
    /// <summary>
    /// The idempotency key was used for another request.
    /// </summary>
    IdempotencyConflict,
    Timeout,
    TooLarge,
    Unprocessable,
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
