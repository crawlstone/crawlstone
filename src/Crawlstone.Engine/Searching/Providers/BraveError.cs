using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Searching.Providers;

internal sealed record BraveError
{
    [JsonPropertyName("error")]
    public BraveErrorDetail? Error { get; init; }
}
