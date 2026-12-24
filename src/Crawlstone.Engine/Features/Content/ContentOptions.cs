using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Content;

/// <summary>What of a page is kept.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ContentOptions
{
    public bool MainOnly { get; init; } = true;

    // CSS selectors; any include turns main content extraction off
    public IReadOnlyList<string> Include { get; init; } = [];

    public IReadOnlyList<string> Exclude { get; init; } = [];

    public bool RemoveBase64Images { get; init; } = true;

    // A request says it in a part of its own, see `ScrapeOptions.Documents`
    [JsonIgnore]
    public DocumentOptions Documents { get; init; } = new();
}
