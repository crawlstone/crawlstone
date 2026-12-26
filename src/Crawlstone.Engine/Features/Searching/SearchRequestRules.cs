using System.Text.RegularExpressions;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Scraping.Requests;
using Crawlstone.Engine.Features.Searching.Pipeline;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Validation;

namespace Crawlstone.Engine.Features.Searching;

// What a search may ask for; the refusal names every field that breaks a rule
internal static partial class SearchRequestRules
{
    private static readonly SearchRequestValidator Validator = new();

    private static readonly Uri AnyPage = new("https://example.org/");

    // The request as searched: one line of query, each source once, domains as URLs hold them
    public static SearchRequest Check(SearchRequest request)
    {
        var trimmed = request with
        {
            Query = HitText.WithoutControls(request.Query).Trim(),
            Location = LocationOf(request.Location)
        };

        Validator.ValidateOrRefuse(trimmed);
        if (trimmed.Scrape is { } scrape) Check(scrape);

        return trimmed with
        {
            Sources = [.. trimmed.Sources.Distinct()],
            IncludeDomains = [.. trimmed.IncludeDomains.Select(domain => Domains.HostOf(domain)!)],
            ExcludeDomains = [.. trimmed.ExcludeDomains.Select(domain => Domains.HostOf(domain)!)]
        };
    }

    // null passes: a search needs no country
    public static bool IsCountry(string? country) => country is null || Country().IsMatch(country);

    // null passes: a search needs no language
    public static bool IsLanguage(string? language) => language is null || Language().IsMatch(language);

    // Once before the search, or every hit would fail for the same reason
    private static void Check(ScrapeOptions options)
    {
        try
        {
            ScrapeRequestRules.Check(options.For(AnyPage));
        }
        catch (CrawlstoneException exception) when (exception.Error.Details is { } details)
        {
            var renamed = details.ToDictionary(field => $"scrape.{field.Key}", field => field.Value);
            var error = exception.Error with
            {
                Details = renamed
            };

            throw new CrawlstoneException(error);
        }
    }

    private static string? LocationOf(string? sent)
    {
        if (sent is null) return null;

        var location = HitText.WithoutControls(sent).Trim();
        return location.Length > 0
            ? location
            : null;
    }

    [GeneratedRegex(@"^[a-z]{2}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Country();

    // What SearXNG takes: a script tag such as `zh-Hans` it refuses
    [GeneratedRegex(@"^[a-z]{2,3}(-[a-z]{2})?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Language();
}
