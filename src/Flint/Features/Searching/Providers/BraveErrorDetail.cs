using System.Text.Json.Serialization;

namespace Flint.Features.Searching.Providers;

internal sealed record BraveErrorDetail
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }
}
