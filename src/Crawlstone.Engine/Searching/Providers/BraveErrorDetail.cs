using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Searching.Providers;

internal sealed record BraveErrorDetail
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }
}
