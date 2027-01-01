using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Providers;

internal sealed record LitescrapeResult
{
    [JsonPropertyName("link")]
    public string? Link { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("snippet")]
    public string? Snippet { get; init; }

    [JsonPropertyName("date")]
    public string? Date { get; init; }

    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; init; }

    [JsonPropertyName("original")]
    public string? Original { get; init; }

    [JsonPropertyName("original_width")]
    public int? OriginalWidth { get; init; }

    [JsonPropertyName("original_height")]
    public int? OriginalHeight { get; init; }
}
