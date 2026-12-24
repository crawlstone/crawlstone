using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching.Providers;

internal sealed record BraveErrorDetail
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }
}
