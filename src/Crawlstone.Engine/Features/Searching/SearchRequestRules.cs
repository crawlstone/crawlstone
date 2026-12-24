using System.Globalization;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Scraping.Requests;
using Crawlstone.Engine.Features.Searching.Pipeline;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>What a search may ask for; the refusal names every field that breaks a rule.</summary>
internal static partial class SearchRequestRules
{
    private const int MaxQueryLength = 500;

    private const int MaxLocationLength = 200;

    private const int MaxLimit = 100;

    private const int MaxDomains = 20;

    private const int MinTimeoutMs = 1_000;

    private const int MaxTimeoutMs = 300_000;

    private static readonly HashSet<string> Credentials =
        new(["Authorization", "Cookie", "Proxy-Authorization"], StringComparer.OrdinalIgnoreCase);

    private static readonly Uri AnyPage = new("https://example.org/");

    /// <summary>The request as searched: one line of query, each source once, domains as URLs hold them.</summary>
    public static SearchRequest Check(SearchRequest request)
    {
        var query = HitText.WithoutControls(request.Query).Trim();
        var location = LocationOf(request.Location);

        Refuse(
            ("query", ProblemOfQuery(query)),
            ("limit", request.Limit is < 1 or > MaxLimit ? $"The limit must be between 1 and {MaxLimit}." : null),
            ("sources", ProblemOf(request.Sources)),
            ("timeRange", ProblemOf(request.TimeRange)),
            ("country", ProblemOfCountry(request.Country)),
            ("language", ProblemOfLanguage(request.Language)),
            ("location", ProblemOfLocation(location)),
            ("includeDomains", ProblemOfDomains(request.IncludeDomains)),
            ("excludeDomains", ProblemOfDomains(request.ExcludeDomains)),
            ("timeoutMs", ProblemOfTimeout(request.TimeoutMs)),
            ("scrape.browser.actions", ProblemOfActions(request.Scrape)),
            ("scrape.request.headers", ProblemOfHeaders(request.Scrape))
        );

        if (request.Scrape is { } scrape) Check(scrape);

        return request with
        {
            Query = query,
            Location = location,
            Sources = [.. request.Sources.Distinct()],
            IncludeDomains = [.. request.IncludeDomains.Select(domain => Domains.HostOf(domain)!)],
            ExcludeDomains = [.. request.ExcludeDomains.Select(domain => Domains.HostOf(domain)!)]
        };
    }

    /// <summary>Whether a search takes this country. It needs none.</summary>
    public static bool IsCountry(string? country) => country is null || Country().IsMatch(country);

    /// <summary>Whether a search takes this language. It needs none.</summary>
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

    private static void Refuse(params (string Field, string? Problem)[] checks)
    {
        var broken = checks
            .Where(check => check.Problem is not null)
            .ToDictionary(check => check.Field, check => new[] { check.Problem! });
        if (broken.Count == 0) return;

        var first = broken.Values.First()[0];
        var error = new CrawlstoneError(ErrorCode.InvalidRequest, first)
        {
            Details = broken
        };

        throw new CrawlstoneException(error);
    }

    private static string? ProblemOfQuery(string query) =>
        query.Length is 0 or > MaxQueryLength
            ? $"The query needs 1 to {MaxQueryLength} characters."
            : null;

    private static string? ProblemOf(IReadOnlyList<SearchSource> sources) =>
        sources.Count == 0 || sources.Any(source => !Enum.IsDefined(source))
            ? "Name at least one source: web, news or images."
            : null;

    private static string? ProblemOf(TimeRange? range) =>
        range switch
        {
            null or { Preset: not null } => null,
            { From: { } from, To: { } to } when from <= to => null,
            _ => "A time range is day, week, month, year, or `from` and `to` with `from` first."
        };

    // A form of one site is none of the next, and nobody chose the sites a search finds
    private static string? ProblemOfActions(ScrapeOptions? scrape) =>
        scrape?.Browser is { Actions.Count: > 0 }
            ? "A search takes no actions: they would run on every site it finds."
            : null;

    // For the same reason: a password would go to whatever sites the search finds. Never quotes a value
    private static string? ProblemOfHeaders(ScrapeOptions? scrape) =>
        scrape is { Request.Headers: { } headers } && headers.Keys.Any(Credentials.Contains)
            ? "A search takes no `Authorization`, `Cookie` or `Proxy-Authorization`: "
                + "they would go to every site it finds."
            : null;

    private static string? ProblemOfCountry(string? country) =>
        IsCountry(country)
            ? null
            : "The country must be a two-letter code, such as `at`.";

    private static string? ProblemOfLanguage(string? language) =>
        IsLanguage(language)
            ? null
            : "The language must be a code such as `de` or `de-AT`.";

    private static string? LocationOf(string? sent)
    {
        if (sent is null) return null;

        var location = HitText.WithoutControls(sent).Trim();
        return location.Length > 0
            ? location
            : null;
    }

    private static string? ProblemOfLocation(string? location) =>
        location is { Length: > MaxLocationLength }
            ? $"The location can have up to {MaxLocationLength} characters."
            : null;

    private static string? ProblemOfDomains(IReadOnlyList<string> domains)
    {
        if (domains.Count > MaxDomains) return $"There can be up to {MaxDomains} domains.";

        return domains.All(domain => Domains.HostOf(domain) is not null)
            ? null
            : "A domain is a host name such as `example.org`, without a scheme or a path.";
    }

    private static string? ProblemOfTimeout(int milliseconds) =>
        milliseconds is < MinTimeoutMs or > MaxTimeoutMs
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"The timeout must be between {MinTimeoutMs} and {MaxTimeoutMs} milliseconds.")
            : null;

    [GeneratedRegex(@"^[a-z]{2}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Country();

    // What SearXNG takes: a script tag such as `zh-Hans` it refuses
    [GeneratedRegex(@"^[a-z]{2,3}(-[a-z]{2})?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Language();
}
