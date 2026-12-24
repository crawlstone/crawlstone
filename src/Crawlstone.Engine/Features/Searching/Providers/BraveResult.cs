using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching.Providers;

internal sealed record BraveResult
{
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    // The date of the page, and `age` the same in words
    [JsonPropertyName("page_age")]
    public string? PageAge { get; init; }

    [JsonPropertyName("age")]
    public string? Age { get; init; }

    [JsonPropertyName("thumbnail")]
    public BraveImage? Thumbnail { get; init; }

    // Of an image hit: the image itself
    [JsonPropertyName("properties")]
    public BraveImage? Properties { get; init; }
}
