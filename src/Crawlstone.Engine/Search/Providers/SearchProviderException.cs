using System.Net.Http.Headers;

namespace Crawlstone.Engine.Search.Providers;

// The API caller reads the detail: a sentence of our own, never a quote of the provider or an exception
internal sealed class SearchProviderException(SearchFailureReason reason, string detail, Exception? inner = null)
    : Exception(detail, inner)
{
    public SearchFailureReason Reason { get; } = reason;

    // The provider asked to be left alone for a moment, with a 429
    public bool IsThrottled { get; init; }

    // The provider did not take the query as it was sent, with a 400
    public bool IsRefusedQuery { get; init; }

    // It was well enough to be believed that there is nothing, though another provider may know better
    public bool FoundNothing { get; init; }

    public RetryConditionHeaderValue? RetryAfter { get; init; }
}
