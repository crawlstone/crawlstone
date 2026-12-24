using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>Brave's answer: web hits under `web.results`, news and images under `results`.</summary>
internal sealed record BraveAnswer
{
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("web")]
    public BraveResults? Web { get; init; }

    [JsonPropertyName("results")]
    public IReadOnlyList<BraveResult?>? Results { get; init; }
}
