using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Firecrawl.Search;

// No parameter is dropped without a warning
internal sealed class CompatSearchMapper(CompatOptionsMapper scraping, TimeProvider time)
{
    private const int MaxQueryLength = 500;
    private const string Query = "query";
    private const string ScrapeOptionsField = "scrapeOptions";
    private static readonly Uri AnyPage = new("https://example.org/");

    // What changes nothing a caller could see
    private static readonly HashSet<string> Silent = new(StringComparer.Ordinal)
    {
        "integration", "origin", "auditMetadata", "deduplicateSimilarURLs", "ignoreInvalidURLs"
    };

    public async Task<MappedSearch> MapAsync(CompatSearchRequest sent, CancellationToken cancellationToken)
    {
        var warnings = new List<string>();
        var categories = NamedOption.ListOf("categories", sent.Categories)
            .Select(option => (Option: option, Category: CompatCategory.Of(option)))
            .ToList();
        var sources = NamedOption.ListOf("sources", sent.Sources);
        var kinds = sources
            .Select(SourceOf)
            .Distinct()
            .ToList();

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var tbs = AgreedOn(sources, "tbs", sent.Tbs, warnings);
        var filter = CompatTimeFilter.Of(tbs, sent.Date, today);
        var location = AgreedOn(sources, "location", sent.Location, warnings);
        var country = CountryOf(sent.Country, location);
        var language = LanguageOf(country, warnings);
        var chosen = categories
            .Select(entry => entry.Category)
            .Distinct()
            .ToList();
        var isPrivate = AsksForNoRetention(sent);
        var scrape = await ScrapeOf(sent, isPrivate, warnings, cancellationToken);

        warnings.AddRange(filter.Warnings);
        warnings.AddRange(categories.SelectMany(entry => UnknownOf(entry.Option, "type")));
        warnings.AddRange(sources.SelectMany(source => UnknownOf(source, "type", "tbs", "location")));
        warnings.AddRange(UnknownOf(sent));
        if (isPrivate) warnings.Add("Crawlstone keeps the query in its request log, also with zero data retention.");
        if (chosen.Count > 1 && chosen.Contains(CompatCategory.Pdf))
            warnings.Add("Crawlstone narrows to PDF files of the other categories' sites, not to either of them.");
        if (filter.SortsByDate && !kinds.Contains(SearchSource.News))
            warnings.Add("`sbd:1` sorts news only, the one source whose hits have dates.");

        var defaults = new SearchRequest { Query = "" };
        var request = defaults with
        {
            Query = QueryOf(sent.Query, chosen),
            Limit = sent.Limit ?? defaults.Limit,
            Sources = kinds.Count == 0 ? defaults.Sources : kinds,
            TimeRange = filter.Range,
            Country = country,
            Language = language,
            Location = location,
            IncludeDomains = DomainsOf(sent.IncludeDomains, chosen),
            ExcludeDomains = sent.ExcludeDomains ?? defaults.ExcludeDomains,
            SafeSearch = sent.Safe ?? defaults.SafeSearch,
            TimeoutMs = sent.Timeout ?? defaults.TimeoutMs,
            Scrape = scrape
        };

        return new MappedSearch(request, chosen, filter.SortsByDate, [.. warnings.Distinct()]);
    }

    private static SearchSource SourceOf(NamedOption sent) =>
        sent.Name switch
        {
            "web" => SearchSource.Web,
            "news" => SearchSource.News,
            "images" => SearchSource.Images,
            _ => throw CompatRefusals.Of(
                sent.Path,
                $"Crawlstone does not support the source {CompatRefusals.Quote(sent.Name)}. " +
                "It has web, news and images.")
        };

    // A search has one time range and one country, whatever each source asks for
    private static string? AgreedOn(
        IReadOnlyList<NamedOption> sources, string name, string? shared, List<string> warnings)
    {
        var asked = sources
            .Select(source => TextOf(source, name) ?? shared)
            .Distinct()
            .ToList();
        if (asked is [var only]) return only;
        if (asked.Count > 1)
            warnings.Add($"Crawlstone takes one `{name}` for all sources, so those of single sources were ignored.");

        return shared;
    }

    private static string? TextOf(NamedOption source, string name)
    {
        if (source.Json.ValueKind is not JsonValueKind.Object) return null;
        if (!source.Json.TryGetProperty(name, out var value) || value.ValueKind is JsonValueKind.Null) return null;

        return value.ValueKind is JsonValueKind.String
            ? value.GetString()
            : throw CompatRefusals.Of($"{source.Path}.{name}", $"`{source.Path}.{name}` must be a text.");
    }

    // The search itself warns when the provider that answered took no place
    private static string? CountryOf(string? country, string? location) =>
        string.IsNullOrWhiteSpace(location)
            ? country
            : country ?? CompatPlaces.CountryOf(location);

    // Firecrawl's request can't name one, and without it SearXNG would ignore the country
    private static string? LanguageOf(string? country, List<string> warnings)
    {
        if (country is null || CountryLanguages.Of(country) is not var (language, isOneOfSeveral)) return null;

        if (isOneOfSeveral)
            warnings.Add(
                $"Crawlstone asks for pages of `{country}` in `{language}`, though it has other languages too.");

        return language;
    }

    private static string QueryOf(string? query, IReadOnlyList<CompatCategory> categories)
    {
        if (string.IsNullOrWhiteSpace(query)) throw CompatRefusals.Of(Query, "`query` is required.");

        var operators = string.Concat(categories
            .Where(category => category.Operator is not null)
            .Select(category => $" {category.Operator}"));
        if (operators.Length == 0) return query;

        var narrowed = query.Trim() + operators;
        return narrowed.Length <= MaxQueryLength
            ? narrowed
            : throw CompatRefusals.Of(
                Query, $"With its category the `query` can have up to {MaxQueryLength - operators.Length} characters.");
    }

    private static IReadOnlyList<string> DomainsOf(
        IReadOnlyList<string>? included, IReadOnlyList<CompatCategory> categories)
    {
        var sites = categories
            .SelectMany(category => category.Sites)
            .ToList();
        if (sites.Count == 0) return included ?? [];

        return included is null or []
            ? sites
            : throw CompatRefusals.Of(
                "includeDomains", "`includeDomains` can't be sent with a category that names its own sites.");
    }

    private static bool AsksForNoRetention(CompatSearchRequest sent) =>
        sent.ZeroDataRetention is true
        || (sent.Enterprise is { ValueKind: JsonValueKind.Array } words
            && words.EnumerateArray().Any(word => word.ToString() is "zdr" or "anon"));

    // Without formats nothing is scraped, as Firecrawl does it
    private async Task<ScrapeOptions?> ScrapeOf(
        CompatSearchRequest sent, bool isPrivate, List<string> warnings, CancellationToken cancellationToken)
    {
        if (sent.ScrapeOptions is not { ValueKind: not JsonValueKind.Null } json) return null;

        var options = CompatJson.Read<CompatScrapeOptions>(json, ScrapeOptionsField);
        if (options.Formats is null or [])
        {
            var isIgnored = json.EnumerateObject().Any(member =>
                member.Name != "formats" && !Silent.Contains(member.Name));
            if (isIgnored) warnings.Add($"Without `{ScrapeOptionsField}.formats` no hit is scraped.");
            return null;
        }

        warnings.AddRange(options.Others.Keys
            .Where(name => !Silent.Contains(name) && !UnsupportedOptions.IsKnown(name))
            .Select(name => Unsupported($"{ScrapeOptionsField}.{SentNames.Of(name)}")));
        var asked = options with
        {
            ZeroDataRetention = isPrivate || options.ZeroDataRetention is true,
            // The others were named above, with their place in this request
            Others = options.Others
                .Where(option => UnsupportedOptions.IsKnown(option.Key))
                .ToDictionary()
        };

        var mapped = await CompatRefusals.Within(
            ScrapeOptionsField, () => scraping.MapAsync(asked, AnyPage, cancellationToken));
        warnings.AddRange(mapped.Warnings);

        return mapped.Options;
    }

    private static IEnumerable<string> UnknownOf(NamedOption sent, params string[] known) =>
        sent.Json.ValueKind is JsonValueKind.Object
            ? sent.Json
                .EnumerateObject()
                .Where(member => !known.Contains(member.Name) && member.Value.ValueKind is not JsonValueKind.Null)
                .Select(member => Unsupported($"{sent.Path}.{SentNames.Of(member.Name)}"))
            : [];

    private static IEnumerable<string> UnknownOf(CompatSearchRequest sent) =>
        sent.Others
            .Where(option => !Silent.Contains(option.Key) && !IsAsUsual(option.Key, option.Value))
            .Select(option => Unsupported(SentNames.Of(option.Key)));

    // `highlights: false` asks for what Crawlstone does anyway
    private static bool IsAsUsual(string name, JsonElement value) =>
        value.ValueKind is JsonValueKind.Null
        || (name == "highlights" && value.ValueKind is JsonValueKind.False)
        || (name == "threatProtection" && !UnsupportedOptions.IsUnsupported(name, value));

    private static string Unsupported(string field) => $"Crawlstone does not support `{field}` and ignored it.";
}
