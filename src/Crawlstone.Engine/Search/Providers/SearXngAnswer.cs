using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Providers;

// What SearXNG's `/search?format=json` answers, as far as Crawlstone reads it
internal sealed record SearXngAnswer
{
    [JsonPropertyName("results")]
    public required IReadOnlyList<SearXngResult?>? Results { get; init; }

    // Pairs of engine and reason
    [JsonPropertyName("unresponsive_engines")]
    public IReadOnlyList<JsonElement>? UnresponsiveEngines { get; init; }

    [JsonIgnore]
    public IReadOnlyList<string> FailedEngines =>
    [
        .. (UnresponsiveEngines ?? [])
            .Where(engine => engine.ValueKind is JsonValueKind.Array && engine.GetArrayLength() > 0)
            .Select(engine => engine[0])
            .Where(name => name.ValueKind is JsonValueKind.String)
            .Select(name => name.GetString()!)
    ];
}
