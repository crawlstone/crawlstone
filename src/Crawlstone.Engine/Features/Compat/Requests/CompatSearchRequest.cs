using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>The body of POST `/v2/search`, under Firecrawl's names. What is null was not sent.</summary>
internal sealed record CompatSearchRequest
{
    public string? Query { get; init; }

    public int? Limit { get; init; }

    // Names and objects, mixed
    public IReadOnlyList<JsonElement>? Sources { get; init; }

    // Names and objects, mixed
    public IReadOnlyList<JsonElement>? Categories { get; init; }

    public IReadOnlyList<string>? IncludeDomains { get; init; }

    public IReadOnlyList<string>? ExcludeDomains { get; init; }

    public string? Tbs { get; init; }

    public CompatDateRange? Date { get; init; }

    public string? Location { get; init; }

    public string? Country { get; init; }

    public bool? Safe { get; init; }

    public int? Timeout { get; init; }

    // Read once it is known that the hits are scraped
    public JsonElement? ScrapeOptions { get; init; }

    public bool? ZeroDataRetention { get; init; }

    // A boolean in the first release of the SDK, a list of words in later ones
    public JsonElement? Enterprise { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement> Others { get; init; } = [];
}
