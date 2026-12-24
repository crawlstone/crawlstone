using System.ClientModel;
using System.ClientModel.Primitives;
using System.Globalization;

namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>
/// What Crawlstone reads of a provider's error. Not its message, which can repeat the key or the prompt.
/// </summary>
internal sealed record ProviderError(int Status, TimeSpan? RetryAfter)
{
    private const string RetryAfterHeader = "Retry-After";

    // Nothing came back at all
    public bool IsUnreachable => Status == 0;

    public bool IsPassing => IsUnreachable || Status is 408 or 429 or >= 500;

    public static ProviderError Of(ClientResultException exception, DateTimeOffset now) =>
        new(exception.Status, FindRetryAfter(exception.GetRawResponse(), now));

    private static TimeSpan? FindRetryAfter(PipelineResponse? response, DateTimeOffset now)
    {
        if (response is null || !response.Headers.TryGetValue(RetryAfterHeader, out var text)) return null;
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
            return TimeSpan.FromSeconds(seconds);

        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)
            ? date - now
            : null;
    }
}
