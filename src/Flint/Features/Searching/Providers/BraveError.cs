using System.Text.Json.Serialization;

namespace Flint.Features.Searching.Providers;

internal sealed record BraveError
{
    [JsonPropertyName("error")]
    public BraveErrorDetail? Error { get; init; }
}
