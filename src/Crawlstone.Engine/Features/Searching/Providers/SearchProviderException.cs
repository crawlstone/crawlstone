using System.Net.Http.Headers;

namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>
/// The only failure of a provider. The caller of the API reads the detail, so it is a sentence of Crawlstone's own and
/// quotes nothing the provider or an exception said.
/// </summary>
internal sealed class SearchProviderException(SearchFailureReason reason, string detail, Exception? inner = null)
    : Exception(detail, inner)
{
    public SearchFailureReason Reason { get; } = reason;

    /// <summary>The provider asked to be left alone for a moment, with a 429.</summary>
    public bool IsThrottled { get; init; }

    /// <summary>The provider did not take the query as it was sent, with a 400.</summary>
    public bool IsRefusedQuery { get; init; }

    public RetryConditionHeaderValue? RetryAfter { get; init; }
}
