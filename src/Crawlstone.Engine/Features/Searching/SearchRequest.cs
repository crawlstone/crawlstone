using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>A web search.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SearchRequest
{
    public required string Query { get; init; }

    public int Limit { get; init; } = 10;

    public IReadOnlyList<SearchSource> Sources { get; init; } = [SearchSource.Web];

    public TimeRange? TimeRange { get; init; }

    public string? Country { get; init; }

    public string? Language { get; init; }

    // A place in words, as `Vienna,Austria`. Only `/v2` has it: JSON shows and takes no internal member
    internal string? Location { get; init; }

    public IReadOnlyList<string> IncludeDomains { get; init; } = [];

    public IReadOnlyList<string> ExcludeDomains { get; init; } = [];

    public bool SafeSearch { get; init; }

    public int TimeoutMs { get; init; } = 60_000;

    // Set, every hit is scraped with these options
    public ScrapeOptions? Scrape { get; init; }
}
