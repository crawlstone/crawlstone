using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// A web search.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SearchRequest
{
    /// <summary>
    /// The words to search for.
    /// </summary>
    public required string Query { get; init; }

    /// <summary>
    /// The most hits of each source.
    /// </summary>
    public int Limit { get; init; } = 10;

    /// <summary>
    /// The kinds of hits to search for, web alone by default.
    /// </summary>
    public IReadOnlyList<SearchSource> Sources { get; init; } = [SearchSource.Web];

    /// <summary>
    /// The time the hits are narrowed to, <c>null</c> for any.
    /// </summary>
    public TimeRange? TimeRange { get; init; }

    /// <summary>
    /// The two-letter code of the country to search in, such as <c>at</c>, <c>null</c> for none.
    /// </summary>
    public string? Country { get; init; }

    /// <summary>
    /// The language to search in, such as <c>de</c> or <c>de-AT</c>, <c>null</c> for none.
    /// </summary>
    public string? Language { get; init; }

    // A place in words, as `Vienna,Austria`. Only `/v2` has it: JSON shows and takes no internal member
    internal string? Location { get; init; }

    /// <summary>
    /// Only hits on these domains or their subdomains are returned.
    /// Empty for all domains.
    /// </summary>
    public IReadOnlyList<string> IncludeDomains { get; init; } = [];

    /// <summary>
    /// Hits on these domains or their subdomains are left out.
    /// </summary>
    public IReadOnlyList<string> ExcludeDomains { get; init; } = [];

    /// <summary>
    /// Whether adult results are filtered strictly.
    /// Brave filters some even without it, and Serper promises nothing.
    /// </summary>
    public bool SafeSearch { get; init; }

    /// <summary>
    /// The time for the whole search with its scrapes, in milliseconds.
    /// </summary>
    public int TimeoutMs { get; init; } = 60_000;

    /// <summary>
    /// How every hit is scraped, <c>null</c> to return the hits alone.
    /// </summary>
    public ScrapeOptions? Scrape { get; init; }
}
