using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Map.Requests;

namespace Crawlstone.Engine.Firecrawl.Map;

// From Firecrawl's map to Crawlstone's, whose defaults are the same
internal static class CompatMapMapper
{
    private static readonly HashSet<string> OfCrawls = new(StringComparer.Ordinal)
    {
        "allowExternalLinks", "allowSubdomains", "crawlEntireDomain", "deduplicateSimilarURLs", "delay", "excludePaths",
        "ignoreRobotsTxt", "includePaths", "maxConcurrency", "maxDiscoveryDepth", "prompt", "regexOnFullURL",
        "robotsUserAgent", "scrapeOptions", "webhook"
    };

    // What changes nothing a caller could see
    private static readonly HashSet<string> Silent = new(StringComparer.Ordinal)
    {
        "auditMetadata", "integration", "origin", "threatProtection"
    };

    public static MappedMap Of(CompatMapRequest sent)
    {
        var warnings = new List<string>();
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
            TimeoutMs = CompatTimeouts.Of(sent.Timeout, warnings) ?? defaults.TimeoutMs,
            UseCache = sent.IgnoreCache is not true
        };

        var others = sent.Others
            .Where(option => !OfCrawls.Contains(option.Key))
            .ToDictionary(option => option.Key, option => option.Value);
        warnings.AddRange(sent.Others
            .Where(option => option.Value.ValueKind is not JsonValueKind.Null)
            .Select(option => WarningOf(option.Key))
            .OfType<string>());
        warnings.AddRange(UnsupportedOptions.WarningsOf(others));

        return new MappedMap(request, warnings);
    }

    private static string? WarningOf(string option) =>
        option switch
        {
            "location" => "Crawlstone maps a site from where it runs and ignored `location`.",
            _ when OfCrawls.Contains(option) => $"`{option}` is an option of a crawl, so the map ignored it.",
            _ when Silent.Contains(option) || UnsupportedOptions.IsKnown(option) => null,
            _ => $"Crawlstone does not support `{SentNames.Of(option)}` and ignored it."
        };
}
