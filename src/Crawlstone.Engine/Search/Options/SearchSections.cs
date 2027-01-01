using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Search.Options;

/// <summary>
/// The settings of the search and of each provider as the dashboard edits them.
/// </summary>
public static class SearchSections
{
    public static EditableSection Search { get; } = new(
        SearchOptions.Section,
        "Search",
        [
            new(
                Name: nameof(SearchOptions.ScrapeConcurrency),
                Label: "Scrapes per search",
                Help: "How many hits of one search are scraped at the same time."),
            new(
                Name: nameof(SearchOptions.MaxPaidCalls),
                Label: "Paid calls per search",
                Help: "How many pages of hits one search may ask of the hosted providers. Each is a call they bill."),
            new(
                Name: nameof(SearchOptions.CooldownSeconds),
                Label: "Provider rest",
                Help: "How long a provider is skipped after a spent quota or a refused key.")
            {
                Unit = "seconds"
            }
        ])
    {
        Description = "What a search does with its hits, and with a provider that refuses it."
    };

    public static EditableSection SearXng { get; } = new(
        SearXngOptions.Section,
        "SearXNG",
        [
            new(
                Name: nameof(SearXngOptions.BaseUrl),
                Label: "Address",
                Help: "Where SearXNG answers, with JSON among its formats. Empty to do without it.")
        ])
    {
        Description = "A search engine of your own, which needs no key."
    };

    public static EditableSection Brave { get; } = new(
        BraveOptions.Section,
        "Brave",
        [
            new(
                Name: nameof(BraveOptions.ApiKey),
                Label: "API key",
                Help: "The key of the Brave search API.",
                IsSecret: true)
        ])
    {
        Description = "The hosted search of Brave, asked once it has a key."
    };

    public static EditableSection Serper { get; } = new(
        SerperOptions.Section,
        "Serper",
        [
            new(
                Name: nameof(SerperOptions.ApiKey),
                Label: "API key",
                Help: "The key of the Serper search API.",
                IsSecret: true)
        ])
    {
        Description = "The hosted search of Serper, asked once it has a key."
    };

    public static EditableSection Litescrape { get; } = new(
        LitescrapeOptions.Section,
        "Litescrape",
        [
            new(
                Name: nameof(LitescrapeOptions.ApiKey),
                Label: "API key",
                Help: "The key of the Litescrape API.",
                IsSecret: true)
        ])
    {
        Description = "The hosted search of Litescrape, asked once it has a key."
    };
}
