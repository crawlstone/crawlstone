using System.Text.Json;
using Flint.Features.Mapping;

namespace Flint.Features.Compat.Requests;

/// <summary>From Firecrawl's map to Flint's, whose defaults are the same.</summary>
internal static class CompatMapMapper
{
    private static readonly HashSet<string> OfCrawls = new(StringComparer.Ordinal)
    {
        "allowExternalLinks", "allowSubdomains", "crawlEntireDomain", "delay", "excludePaths", "includePaths",
        "maxConcurrency", "maxDiscoveryDepth", "regexOnFullURL", "scrapeOptions", "webhook"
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

        var warnings = sent.Others
            .Where(option => option.Value.ValueKind is not JsonValueKind.Null)
            .Select(option => WarningOf(option.Key))
            .OfType<string>()
            .Concat(UnsupportedOptions.WarningsOf(sent.Others));

        return new MappedMap(request, [.. warnings]);
    }

    private static string? WarningOf(string option) =>
        option switch
        {
            "location" => "Flint maps a site from where it runs and ignored `location`.",
            _ when OfCrawls.Contains(option) => $"`{option}` is an option of a crawl, so the map ignored it.",
            _ => null
        };
}
