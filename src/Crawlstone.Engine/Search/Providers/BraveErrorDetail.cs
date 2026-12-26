using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Providers;

internal sealed record BraveErrorDetail
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }
}
