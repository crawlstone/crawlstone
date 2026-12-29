using System.Text.Json;
using System.Text.Json.Serialization;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// What Firecrawl's clients may ask of a scrape, under Firecrawl's names; what is null was not sent
internal record CompatScrapeOptions
{
    // Names and objects, mixed
    public IReadOnlyList<JsonElement>? Formats { get; init; }

    public bool? OnlyMainContent { get; init; }

    public IReadOnlyList<string>? IncludeTags { get; init; }

    public IReadOnlyList<string>? ExcludeTags { get; init; }

    public bool? RemoveBase64Images { get; init; }

    // Milliseconds or a selector
    public JsonElement? WaitFor { get; init; }

    public bool? Mobile { get; init; }

    public bool? BlockAds { get; init; }

    public Viewport? Viewport { get; init; }

    public PageColors? ColorScheme { get; init; }

    // `auto` or whether they are read
    public JsonElement? IncludeFrames { get; init; }

    public IReadOnlyList<JsonElement>? Actions { get; init; }

    public IReadOnlyDictionary<string, string>? Headers { get; init; }

    public int? Timeout { get; init; }

    public string? TimeoutBehavior { get; init; }

    public bool? SkipTlsVerification { get; init; }

    public string? Proxy { get; init; }

    public CompatLocation? Location { get; init; }

    public long? MaxAge { get; init; }

    public long? MinAge { get; init; }

    public bool? StoreInCache { get; init; }

    // The cache alone may answer, and the site never hears of the request
    public bool? Lockdown { get; init; }

    public bool? ZeroDataRetention { get; init; }

    // Names and objects, mixed
    public IReadOnlyList<JsonElement>? Parsers { get; init; }

    // What Crawlstone has no field for: `origin`, which every SDK sends, and options it does not support
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Others { get; init; } = [];
}
