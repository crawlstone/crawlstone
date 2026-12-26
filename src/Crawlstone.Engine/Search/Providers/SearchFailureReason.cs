namespace Crawlstone.Engine.Search.Providers;

internal enum SearchFailureReason
{
    RateLimited,
    Unauthorized,
    Unavailable,
    Timeout,
    BadResponse
}
