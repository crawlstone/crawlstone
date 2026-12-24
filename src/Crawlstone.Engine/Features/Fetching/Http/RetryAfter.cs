using System.Net.Http.Headers;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>Reads how long a site asks to be left alone, as seconds or as a date.</summary>
internal sealed class RetryAfter(NetworkClock clock)
{
    private const string Header = "Retry-After";

    public TimeSpan? Read(IReadOnlyDictionary<string, string> headers)
    {
        if (!RetryConditionHeaderValue.TryParse(headers.GetValueOrDefault(Header), out var value)) return null;

        var wait = value.Delta ?? value.Date - clock.Provider.GetUtcNow();

        return wait > TimeSpan.Zero
            ? wait
            : TimeSpan.Zero;
    }
}
