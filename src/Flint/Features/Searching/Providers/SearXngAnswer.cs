using System.Text.Json;
using System.Text.Json.Serialization;

namespace Flint.Features.Searching.Providers;

/// <summary>What SearXNG's `/search?format=json` answers, as far as Flint reads it.</summary>
internal sealed record SearXngAnswer
{
    [JsonPropertyName("results")]
    public required IReadOnlyList<SearXngResult?>? Results { get; init; }

    // Pairs of engine and reason
    [JsonPropertyName("unresponsive_engines")]
    public IReadOnlyList<JsonElement>? UnresponsiveEngines { get; init; }
}
