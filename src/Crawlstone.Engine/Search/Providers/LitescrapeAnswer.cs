using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Providers;

// Litescrape's answer: `organic_results`, `news_results` or `images_results`, by what was asked
internal sealed record LitescrapeAnswer
{
    // Every answer repeats what was asked, also one without a hit
    [JsonPropertyName("search_parameters")]
    public required object SearchParameters { get; init; }

    [JsonPropertyName("organic_results")]
    public IReadOnlyList<LitescrapeResult?>? Organic { get; init; }

    [JsonPropertyName("news_results")]
    public IReadOnlyList<LitescrapeResult?>? News { get; init; }

    [JsonPropertyName("images_results")]
    public IReadOnlyList<LitescrapeResult?>? Images { get; init; }
}
