namespace Crawlstone.Engine.Infrastructure.Errors;

// What went wrong; ErrorCatalog holds each code's wire name and statuses
public enum ErrorCode
{
    InvalidRequest,
    Unauthorized,
    Forbidden,
    MethodNotAllowed,
    BlockedAddress,
    RobotsDenied,
    NotFound,
    NotCached,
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
    Unavailable,
    Internal
}
