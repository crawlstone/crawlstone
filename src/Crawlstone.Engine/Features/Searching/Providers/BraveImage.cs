using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching.Providers;

internal sealed record BraveImage
{
    [JsonPropertyName("src")]
    public string? Source { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("width")]
    public int? Width { get; init; }

    [JsonPropertyName("height")]
    public int? Height { get; init; }
}
