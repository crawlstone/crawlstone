namespace Crawlstone.Engine.Features.Searching.Providers;

internal enum SearchFailureReason
{
    RateLimited,
    Unauthorized,
    Unavailable,
    Timeout,
    BadResponse
}
