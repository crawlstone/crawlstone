using System.Text.Json.Serialization;

namespace Crawlstone.Features.Searching.Providers;

internal sealed record BraveError
{
    [JsonPropertyName("error")]
    public BraveErrorDetail? Error { get; init; }
}
