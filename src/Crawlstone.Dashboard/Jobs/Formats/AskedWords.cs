using System.Text.Json;
using Crawlstone.Dashboard.Formats;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Dashboard.Jobs.Formats;

// What a job was asked for, where it differs from the defaults; a field it doesn't know says nothing
internal static class AskedWords
{
    private const int DefaultLimit = 1_000;

    private const int DefaultTimeoutMs = 60_000;

    public static IReadOnlyList<string> Of(JobKind kind, JsonElement request)
    {
        var sentences = new List<string>();
        if (request.ValueKind is not JsonValueKind.Object) return sentences;

        if (kind is JobKind.Crawl) AddCrawl(sentences, request);
        AddBatch(sentences, request);
        if (Member(request, "scrape") is { } scrape) AddScrape(sentences, scrape);

        return sentences;
    }

    private static void AddCrawl(List<string> sentences, JsonElement request)
    {
        var limit = Number(request, "limit") is { } asked && asked != DefaultLimit
            ? Count(asked, "page", "pages")
            : null;
        var depth = Number(request, "maxDepth") is { } deep
            ? Count(deep, "link", "links") + " deep"
            : null;
        if (limit is not null) sentences.Add($"Up to {limit}{(depth is null ? "" : $", {depth}")}.");
        else if (depth is not null) sentences.Add($"Follows links up to {depth}.");

        if (Texts(request, "includePaths") is { Count: > 0 } include)
            sentences.Add($"Only paths matching {List(include)}.");
        if (Texts(request, "excludePaths") is { Count: > 0 } exclude)
            sentences.Add($"Leaves out paths matching {List(exclude)}.");
        if (Flag(request, "matchFullUrl") is true) sentences.Add("The patterns match the whole address.");

        switch (Text(request, "sitemap"))
        {
            case "skip": sentences.Add("Ignores the sitemap."); break;
            case "only": sentences.Add("Takes the addresses of the sitemap only."); break;
        }

        if (Flag(request, "entireDomain") is true) sentences.Add("Goes anywhere on the site.");
        if (Flag(request, "subdomains") is true) sentences.Add("Includes subdomains.");
        if (Flag(request, "externalLinks") is true) sentences.Add("Follows links to other sites.");
        if (Flag(request, "ignoreQueryParameters") is false)
            sentences.Add("Addresses that differ in their query count as different pages.");
    }

    private static void AddBatch(List<string> sentences, JsonElement request)
    {
        if (Flag(request, "ignoreInvalidUrls") is true) sentences.Add("Skips addresses that can't be read.");
        if (Number(request, "delayMs") is { } delay && delay > 0)
            sentences.Add($"Waits {DurationWords.Of(delay)} between pages.");
        if (Number(request, "concurrency") is { } at)
            sentences.Add($"Fetches {Count(at, "page", "pages")} at a time.");
    }

    private static void AddScrape(List<string> sentences, JsonElement scrape)
    {
        var formats = FormatsOf(scrape);
        if (formats.Count > 0 && formats is not ["markdown"])
            sentences.Add($"Takes {List([.. formats.Select(FormatName)])}.");

        if (Member(scrape, "content") is { } content) AddContent(sentences, content);
        if (Member(scrape, "browser") is { } browser) AddBrowser(sentences, browser);
        if (Member(scrape, "request") is { } request) AddRequest(sentences, request);
        if (Member(scrape, "cache") is { } cache) AddCache(sentences, cache);
        if (Member(scrape, "documents") is { } documents) AddDocuments(sentences, documents);
    }

    private static void AddContent(List<string> sentences, JsonElement content)
    {
        if (Flag(content, "mainOnly") is false) sentences.Add("Keeps the whole page, not only its main content.");
        if (Texts(content, "include") is { Count: > 0 } include)
            sentences.Add($"Keeps only the parts matching {List(include)}.");
        if (Texts(content, "exclude") is { Count: > 0 } exclude)
            sentences.Add($"Leaves out the parts matching {List(exclude)}.");
        if (Flag(content, "removeBase64Images") is false) sentences.Add("Keeps images that are written into the page.");
    }

    private static void AddBrowser(List<string> sentences, JsonElement browser)
    {
        switch (Text(browser, "mode"))
        {
            case "always": sentences.Add("Always renders pages in a browser."); break;
            case "never": sentences.Add("Never renders pages in a browser."); break;
        }

        if (Number(browser, "waitForMs") is { } wait && wait > 0)
            sentences.Add($"Waits {DurationWords.Of(wait)} for each page to settle.");
        if (Text(browser, "waitForSelector") is { } selector) sentences.Add($"Waits for {selector}.");
        if (Flag(browser, "mobile") is true) sentences.Add("Looks like a phone.");
        if (Flag(browser, "blockAds") is false) sentences.Add("Loads ads.");
        if (Member(browser, "viewport") is { ValueKind: JsonValueKind.Object } window)
            sentences.Add($"Uses a window of {Number(window, "width")} × {Number(window, "height")}.");
        if (Text(browser, "colorScheme") is "dark") sentences.Add("Asks for dark colors.");
        if (Flag(browser, "includeFrames") is false) sentences.Add("Leaves out frames.");
        if (Member(browser, "actions") is { ValueKind: JsonValueKind.Array } actions && actions.GetArrayLength() > 0)
            sentences.Add($"Runs {Count(actions.GetArrayLength(), "action", "actions")} on each page.");
    }

    private static void AddRequest(List<string> sentences, JsonElement request)
    {
        if (Member(request, "headers") is { ValueKind: JsonValueKind.Object } headers)
        {
            var names = headers.EnumerateObject().Select(header => header.Name).ToList();
            if (names.Count > 0)
                sentences.Add($"Sends its own {(names.Count == 1 ? "header" : "headers")}: {List(names)}.");
        }

        if (Number(request, "timeoutMs") is { } timeout && timeout != DefaultTimeoutMs)
            sentences.Add($"Gives each page {DurationWords.Of(timeout)}.");
        if (Flag(request, "skipTlsVerification") is true) sentences.Add("Accepts untrusted certificates.");

        switch (Text(request, "proxy"))
        {
            case "always": sentences.Add("Always fetches through a proxy."); break;
            case "never": sentences.Add("Never uses a proxy."); break;
        }

        if (Text(request, "country") is { } country) sentences.Add($"Fetches from {country.ToUpperInvariant()}.");
        if (Texts(request, "languages") is { Count: > 0 } languages)
            sentences.Add($"Asks for the languages {List(languages)}.");
    }

    private static void AddCache(List<string> sentences, JsonElement cache)
    {
        if (Number(cache, "maxAgeMs") is { } most)
            sentences.Add(most == 0
                ? "Fetches every page anew."
                : $"Takes cached pages up to {DurationWords.Of(most)} old.");
        if (Number(cache, "minAgeMs") is { } least)
            sentences.Add($"Takes only cached pages at least {DurationWords.Of(least)} old.");
        if (Flag(cache, "store") is false) sentences.Add("Doesn't keep pages in the cache.");
    }

    private static void AddDocuments(List<string> sentences, JsonElement documents)
    {
        if (Flag(documents, "parse") is false) sentences.Add("Doesn't read PDFs and other documents.");
        if (Number(documents, "maxPages") is { } pages)
            sentences.Add($"Reads at most {Count(pages, "page", "pages")} of a document.");
        if (Flag(documents, "pages") is true) sentences.Add("Gives the pages of a PDF one by one.");
        if (Flag(documents, "pageMarkers") is true) sentences.Add("Marks where the pages of a PDF begin.");
    }

    // Each a name or an object with its `type`
    private static List<string> FormatsOf(JsonElement scrape) =>
        Member(scrape, "formats") is { ValueKind: JsonValueKind.Array } formats
            ?
            [
                .. formats.EnumerateArray()
                    .Select(format => format.ValueKind is JsonValueKind.String
                        ? format.GetString()
                        : Text(format, "type"))
                    .OfType<string>()
            ]
            : [];

    private static string FormatName(string format) =>
        format switch
        {
            "html" => "HTML",
            "rawHtml" => "raw HTML",
            "rawBase64" => "the raw bytes",
            "screenshot" => "screenshots",
            "phoneNumbers" => "phone numbers",
            "json" => "JSON",
            "summary" => "a summary",
            "question" => "an answer",
            _ => format
        };

    private static string List(IReadOnlyList<string> items) =>
        items.Count switch
        {
            0 => "",
            1 => items[0],
            _ => $"{string.Join(", ", items.Take(items.Count - 1))} and {items[^1]}"
        };

    private static string Count(long number, string one, string many) =>
        $"{number:N0} {(number == 1 ? one : many)}";

    private static JsonElement? Member(JsonElement element, string name) =>
        element.ValueKind is JsonValueKind.Object && element.TryGetProperty(name, out var value)
            ? value
            : null;

    private static long? Number(JsonElement element, string name) =>
        Member(element, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt64(out var number)
            ? number
            : null;

    private static bool? Flag(JsonElement element, string name) =>
        Member(element, name)?.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };

    private static string? Text(JsonElement element, string name) =>
        Member(element, name) is { ValueKind: JsonValueKind.String } value
            ? value.GetString()
            : null;

    private static List<string> Texts(JsonElement element, string name) =>
        Member(element, name) is { ValueKind: JsonValueKind.Array } values
            ?
            [
                .. values.EnumerateArray()
                    .Where(value => value.ValueKind is JsonValueKind.String)
                    .Select(value => value.GetString()!)
            ]
            : [];
}
