namespace Crawlstone.Features.Searching.Providers;

internal enum SearchFailureReason
{
    RateLimited,
    Unauthorized,
    Unavailable,
    Timeout,
    BadResponse
}
