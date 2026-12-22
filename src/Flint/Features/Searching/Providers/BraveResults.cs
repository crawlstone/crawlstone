using System.Text.Json.Serialization;

namespace Flint.Features.Searching.Providers;

internal sealed record BraveResults
{
    [JsonPropertyName("results")]
    public IReadOnlyList<BraveResult?>? Results { get; init; }
}
