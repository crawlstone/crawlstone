using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>What every failed `/v2` request answers. The SDK reads the error and the code as strings.</summary>
public sealed record CompatErrorBody(string Error, string Code, IReadOnlyList<CompatErrorDetail> Details)
{
    // First, as in Firecrawl's own answers
    [JsonPropertyOrder(-1)]
    public bool Success => false;
}
