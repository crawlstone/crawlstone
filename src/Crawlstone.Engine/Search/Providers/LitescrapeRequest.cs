using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Providers;

internal sealed record LitescrapeRequest
{
    [JsonPropertyName("q")]
    public required string Query { get; init; }

    [JsonPropertyName("num")]
    public int Count { get; init; }

    [JsonPropertyName("start")]
    public int Start { get; init; }

    [JsonPropertyName("gl")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Country { get; init; }

    [JsonPropertyName("hl")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; init; }

    [JsonPropertyName("location")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Location { get; init; }

    [JsonPropertyName("tbs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TimeFilter { get; init; }

    [JsonPropertyName("tbm")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Vertical { get; init; }

    [JsonPropertyName("safe")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Safe { get; init; }

    // Images don't know it
    [JsonPropertyName("fast_mode")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsFast { get; init; }
}
