using System.Text.Json.Serialization;

namespace Crawlstone.Features.Searching.Providers;

internal sealed record BraveErrorDetail
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }
}
