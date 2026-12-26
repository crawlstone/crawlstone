using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Map.Requests;

namespace Crawlstone.Engine.Firecrawl.Map;

// From Firecrawl's map to Crawlstone's, whose defaults are the same
internal static class CompatMapMapper
{
    private static readonly HashSet<string> OfCrawls = new(StringComparer.Ordinal)
    {
        "allowExternalLinks", "allowSubdomains", "crawlEntireDomain", "delay", "excludePaths", "ignoreRobotsTxt",
        "includePaths", "maxConcurrency", "maxDiscoveryDepth", "prompt", "regexOnFullURL", "robotsUserAgent",
        "scrapeOptions", "webhook"
    };

    public static MappedMap Of(CompatMapRequest sent)
    {
        var defaults = new MapRequest
        {
            Url = CompatUrls.Of(sent.Url)
        };

        var request = defaults with
        {
            Search = sent.Search,
            Sitemap = sent.Sitemap ?? defaults.Sitemap,
            IncludeSubdomains = sent.IncludeSubdomains ?? defaults.IncludeSubdomains,
            IgnoreQueryParameters = sent.IgnoreQueryParameters ?? defaults.IgnoreQueryParameters,
            Limit = sent.Limit ?? defaults.Limit,
            TimeoutMs = sent.Timeout ?? defaults.TimeoutMs,
            UseCache = sent.IgnoreCache is not true
        };

        var others = sent.Others
            .Where(option => !OfCrawls.Contains(option.Key))
            .ToDictionary(option => option.Key, option => option.Value);
        var warnings = sent.Others
            .Where(option => option.Value.ValueKind is not JsonValueKind.Null)
            .Select(option => WarningOf(option.Key))
            .OfType<string>()
            .Concat(UnsupportedOptions.WarningsOf(others));

        return new MappedMap(request, [.. warnings]);
    }

    private static string? WarningOf(string option) =>
        option switch
        {
            "location" => "Crawlstone maps a site from where it runs and ignored `location`.",
            _ when OfCrawls.Contains(option) => $"`{option}` is an option of a crawl, so the map ignored it.",
            _ => null
        };
}
