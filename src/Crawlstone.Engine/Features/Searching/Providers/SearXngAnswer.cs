using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>What SearXNG's `/search?format=json` answers, as far as Crawlstone reads it.</summary>
internal sealed record SearXngAnswer
{
    [JsonPropertyName("results")]
    public required IReadOnlyList<SearXngResult?>? Results { get; init; }

    // Pairs of engine and reason
    [JsonPropertyName("unresponsive_engines")]
    public IReadOnlyList<JsonElement>? UnresponsiveEngines { get; init; }
}
