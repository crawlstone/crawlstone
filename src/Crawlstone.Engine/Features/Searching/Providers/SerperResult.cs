using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching.Providers;

internal sealed record SerperResult
{
    [JsonPropertyName("link")]
    public string? Link { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("snippet")]
    public string? Snippet { get; init; }

    [JsonPropertyName("date")]
    public string? Date { get; init; }

    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; init; }

    [JsonPropertyName("imageWidth")]
    public int? ImageWidth { get; init; }

    [JsonPropertyName("imageHeight")]
    public int? ImageHeight { get; init; }
}
