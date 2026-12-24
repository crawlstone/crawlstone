using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching.Providers;

internal sealed record SerperRequest
{
    [JsonPropertyName("q")]
    public required string Query { get; init; }

    [JsonPropertyName("num")]
    public required int Count { get; init; }

    [JsonPropertyName("page")]
    public required int Page { get; init; }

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

    // Google's own parameter, which Serper's reference does not list
    [JsonPropertyName("safe")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Safe { get; init; }
}
