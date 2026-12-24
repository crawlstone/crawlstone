using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>Serper's answer: `organic`, `news` or `images`, by the endpoint.</summary>
internal sealed record SerperAnswer
{
    // Every answer repeats what was asked, also one without a hit
    [JsonPropertyName("searchParameters")]
    public required object SearchParameters { get; init; }

    [JsonPropertyName("organic")]
    public IReadOnlyList<SerperResult?>? Organic { get; init; }

    [JsonPropertyName("news")]
    public IReadOnlyList<SerperResult?>? News { get; init; }

    [JsonPropertyName("images")]
    public IReadOnlyList<SerperResult?>? Images { get; init; }
}
