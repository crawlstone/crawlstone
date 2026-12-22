namespace Flint.Features.Searching.Providers;

internal enum SearchFailureReason
{
    RateLimited,
    Unauthorized,
    Unavailable,
    Timeout,
    BadResponse
}
