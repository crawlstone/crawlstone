using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Providers;

internal sealed record BraveError
{
    [JsonPropertyName("error")]
    public BraveErrorDetail? Error { get; init; }
}
