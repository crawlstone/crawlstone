using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Results;
using Microsoft.AspNetCore.WebUtilities;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// What Firecrawl tells about a page, in one flat object with the page's own meta tags
internal static class CompatMetadata
{
    // Crawlstone has no credits, but clients add these up
    private const int Credits = 1;

    private static readonly string[] OfFetch = ["sourceURL", "url", "proxyUsed", "cacheState"];

    public static IReadOnlyDictionary<string, object> Of(ScrapeResult result, string sourceUrl)
    {
        var known = KnownOf(result, sourceUrl);
        var metadata = known
            .Where(entry => entry.Value is not null)
            .ToDictionary(entry => entry.Key, entry => entry.Value!);

        foreach (var (name, value) in TagsOf(result))
        {
            // Also a known name without a value, or as the Python SDK writes it, which fails on text for a number
            if (!known.ContainsKey(name.Replace("_", "", StringComparison.Ordinal))) metadata[name] = value;
        }

        return metadata;
    }

    // The same without what only a fetch tells
    public static IReadOnlyDictionary<string, object> OfFile(ScrapeResult result, string name)
    {
        var metadata = Of(result, name)
            .Where(entry => !OfFetch.Contains(entry.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        metadata["sourceFile"] = name;

        return metadata;
    }

    private static Dictionary<string, object?> KnownOf(ScrapeResult result, string sourceUrl)
    {
        var (page, openGraph) = (result.Metadata, result.Metadata.OpenGraph);

        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["title"] = page.Title,
            ["description"] = page.Description,
            ["language"] = page.Language,
            ["keywords"] = page.Keywords,
            ["robots"] = page.Robots,
            ["author"] = page.Author,
            ["ogTitle"] = openGraph.GetValueOrDefault("og:title"),
            ["ogDescription"] = openGraph.GetValueOrDefault("og:description"),
            ["ogUrl"] = openGraph.GetValueOrDefault("og:url"),
            ["ogImage"] = openGraph.GetValueOrDefault("og:image"),
            ["ogSiteName"] = openGraph.GetValueOrDefault("og:site_name"),
            ["ogAudio"] = openGraph.GetValueOrDefault("og:audio"),
            ["ogVideo"] = openGraph.GetValueOrDefault("og:video"),
            ["ogDeterminer"] = openGraph.GetValueOrDefault("og:determiner"),
            ["ogLocale"] = openGraph.GetValueOrDefault("og:locale"),
            ["ogLocaleAlternate"] = ListOf(page.AlternateLocales),

            ["favicon"] = page.Favicon,
            ["publishedTime"] = page.PublishedAt,
            ["modifiedTime"] = page.ModifiedAt,
            ["articleTag"] = TagOf(page, "article:tag"),
            ["articleSection"] = TagOf(page, "article:section"),
            ["dcTermsCreated"] = TagOf(page, "dcterms.created"),
            ["dcDateCreated"] = TagOf(page, "dc.date.created"),
            ["dcDate"] = TagOf(page, "dc.date"),
            ["dcTermsType"] = TagOf(page, "dcterms.type"),
            ["dcType"] = TagOf(page, "dc.type"),
            ["dcTermsAudience"] = TagOf(page, "dcterms.audience"),
            ["dcTermsSubject"] = TagOf(page, "dcterms.subject"),
            ["dcSubject"] = TagOf(page, "dc.subject"),
            ["dcDescription"] = TagOf(page, "dc.description"),
            ["dcTermsKeywords"] = TagOf(page, "dcterms.keywords"),

            ["canonicalUrl"] = page.CanonicalUrl,
            ["alternates"] = ListOf(page.Alternates),
            ["headings"] = ListOf(page.Headings),
            ["jsonLd"] = ListOf(page.JsonLd),
            ["sourceURL"] = sourceUrl,
            ["url"] = result.FinalUrl.AbsoluteUri,
            ["statusCode"] = result.StatusCode,
            ["contentType"] = result.ContentType,
            ["etag"] = result.Etag,
            ["markdownSource"] = MarkdownSourceOf(result),
            ["error"] = ErrorOf(result.StatusCode),
            ["numPages"] = page.PagesRead ?? page.PageCount,
            ["totalPages"] = page.PageCount,
            ["scrapeId"] = result.Id,
            // The one of its two names the SDKs know
            ["proxyUsed"] = IsProxied(result.Fetch.Rung) ? "stealth" : "basic",
            ["cacheState"] = result.Fetch.Cache is CacheStatus.Hit ? "hit" : "miss",
            ["cachedAt"] = result.Fetch.CachedAt?.UtcDateTime,
            ["creditsUsed"] = Credits,
            ["partial"] = result.TimedOutFormats is [] ? null : true,
            ["timedOutFormats"] = ListOf(result.TimedOutFormats),

            // Crawlstone has nothing to say here, but no page may say it either
            ["timezone"] = null,
            ["concurrencyLimited"] = null,
            ["concurrencyQueueDurationMs"] = null
        };
    }

    // The SDKs have one text for them all
    private static string? TagOf(PageMetadata page, string name) =>
        page.Meta.TryGetValue(name, out var values)
            ? string.Join(", ", values)
            : null;

    private static object? ListOf<T>(IReadOnlyList<T> found) => found is [] ? null : found;

    private static string? MarkdownSourceOf(ScrapeResult result) =>
        (result.Markdown, result.ContentType?.Split(';')[0].Trim().ToLowerInvariant()) switch
        {
            (null, _) => null,
            (_, "text/markdown") => "markdown-direct",
            (_, "text/html" or "application/xhtml+xml") => "html-conversion",
            _ => null
        };

    private static IEnumerable<KeyValuePair<string, object>> TagsOf(ScrapeResult result)
    {
        var page = result.Metadata;
        var social = page.OpenGraph
            .Concat(page.Twitter)
            .Select(tag => KeyValuePair.Create(tag.Key, (object)tag.Value));

        var others = page.Meta
            .Select(tag => KeyValuePair.Create(tag.Key, tag.Value is [var only] ? only : (object)tag.Value));

        return social.Concat(others);
    }

    // The page was fetched all the same, so a client reads here that it is an error page
    private static string? ErrorOf(int status)
    {
        if (status < StatusCodes.Status400BadRequest) return null;

        var reason = ReasonPhrases.GetReasonPhrase(status);
        return reason.Length > 0
            ? reason
            : $"HTTP {status}";
    }

    private static bool IsProxied(FetchRung rung) => rung is FetchRung.ProxyHttp or FetchRung.ProxyBrowser;
}
