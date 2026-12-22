using System.Text.Json.Serialization;

namespace Flint.Features.Searching.Providers;

internal sealed record SearXngResult
{
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("content")]
    public string? Content { get; init; }

    [JsonPropertyName("publishedDate")]
    public string? PublishedDate { get; init; }

    [JsonPropertyName("img_src")]
    public string? ImageSource { get; init; }

    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; init; }

    // Such as `1500×1000` or `1231x720`
    [JsonPropertyName("resolution")]
    public string? Resolution { get; init; }
}
