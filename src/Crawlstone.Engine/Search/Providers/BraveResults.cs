using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Providers;

internal sealed record BraveResults
{
    [JsonPropertyName("results")]
    public IReadOnlyList<BraveResult?>? Results { get; init; }
}
