namespace Crawlstone.Engine.Searching.Providers;

internal enum SearchFailureReason
{
    RateLimited,
    Unauthorized,
    Unavailable,
    Timeout,
    BadResponse
}
