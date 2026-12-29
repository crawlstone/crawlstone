using System.Text.Json;
using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Results;

namespace Crawlstone.Engine.Content.Metadata;

/// <summary>
/// Reads what a page says about itself from a DOM whose addresses are absolute.
/// </summary>
public static class MetadataReader
{
    private const int MaxTags = 200;

    // A longer one names nothing, and it would be kept with the page
    private const int MaxName = 200;

    private const int MaxHeadings = 500;

    private const int MaxHeadingLength = 1_000;

    private const string AlternateLocale = "og:locale:alternate";

    public static PageMetadata Read(
        IDocument document, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
    {
        var tags = TagsOf(document);
        var jsonLd = JsonLdReader.Read(document);
        var openGraph = Prefixed(tags, "og:");

        return new PageMetadata
        {
            Title = TitleOf(document, openGraph),
            Description = First(tags, "description", "og:description", "twitter:description"),
            Language = LanguageOf(document, headers, openGraph),
            Keywords = First(tags, "keywords"),
            Robots = First(tags, "robots"),
            CanonicalUrl = LinkOf(document, "canonical"),
            Author = First(tags, "author", "article:author") ?? AuthorOf(jsonLd),
            PublishedAt = First(tags, "article:published_time", "datepublished", "date")
                ?? ValueOf(jsonLd, "datePublished")
                ?? MetadataText.Clean(document.QuerySelector("time[pubdate]")?.GetAttribute("datetime")),
            ModifiedAt = First(tags, "article:modified_time", "datemodified", "last-modified")
                ?? ValueOf(jsonLd, "dateModified"),
            SiteName = First(tags, "og:site_name", "application-name"),
            Favicon = LinkOf(document, "icon") ?? LinkOf(document, "apple-touch-icon"),
            OpenGraph = openGraph,
            Twitter = Prefixed(tags, "twitter:"),
            Meta = tags
                .Where(tag => !IsPrefixed(tag.Key))
                .Take(MaxTags)
                .ToDictionary(tag => tag.Key, tag => (IReadOnlyList<string>)tag.Value),
            JsonLd = jsonLd,
            AlternateLocales = tags.GetValueOrDefault(AlternateLocale) ?? [],
            Alternates = AlternatesOf(document),
            Headings = HeadingsOf(document, cancellationToken)
        };
    }

    // Keyed by name, property or itemprop, in lower case
    private static Dictionary<string, List<string>> TagsOf(IDocument document)
    {
        var tags = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var meta in document.QuerySelectorAll("meta[content]"))
        {
            var name = meta.GetAttribute("property") ?? meta.GetAttribute("name") ?? meta.GetAttribute("itemprop");
            var value = MetadataText.Clean(meta.GetAttribute("content"));
            if (string.IsNullOrWhiteSpace(name) || name.Length > MaxName || value is null) continue;

            var key = name.Trim().ToLowerInvariant();
            if (!tags.TryGetValue(key, out var values)) tags[key] = values = [];
            if (values.Count < MaxTags) values.Add(value);
        }

        return tags;
    }

    private static bool IsPrefixed(string key) =>
        key.StartsWith("og:", StringComparison.Ordinal) || key.StartsWith("twitter:", StringComparison.Ordinal);

    private static Dictionary<string, string> Prefixed(Dictionary<string, List<string>> tags, string prefix) =>
        tags
            .Where(tag => tag.Key.StartsWith(prefix, StringComparison.Ordinal))
            .Take(MaxTags)
            .ToDictionary(tag => tag.Key, tag => tag.Value[0]);

    private static string? First(Dictionary<string, List<string>> tags, params string[] names) =>
        names
            .Where(tags.ContainsKey)
            .Select(name => tags[name][0])
            .FirstOrDefault();

    // The head's title; an <svg> has titles of its own
    private static string? TitleOf(IDocument document, Dictionary<string, string> openGraph)
    {
        var title = document
            .QuerySelectorAll("title")
            .FirstOrDefault(element => element.Closest("svg") is null);

        return MetadataText.Clean(SpacedText.Of(title?.TextContent))
            ?? openGraph.GetValueOrDefault("og:title")
            ?? MetadataText.Clean(SpacedText.Of(document.QuerySelector("h1")?.TextContent));
    }

    private static string? LanguageOf(
        IDocument document, IReadOnlyDictionary<string, string> headers, Dictionary<string, string> openGraph)
    {
        var header = headers
            .Where(pair => string.Equals(pair.Key, "content-language", StringComparison.OrdinalIgnoreCase))
            .Select(pair => pair.Value)
            .FirstOrDefault();

        return MetadataText.Clean(document.DocumentElement.GetAttribute("lang"))
            ?? MetadataText.Clean(header)
            ?? openGraph.GetValueOrDefault("og:locale");
    }

    private static string? LinkOf(IDocument document, string relation) =>
        MetadataText.Clean(document.QuerySelector($"link[rel~='{relation}' i][href]")?.GetAttribute("href"));

    // A stylesheet can be an alternate too, but not one of the page
    private static IReadOnlyList<AlternateLink> AlternatesOf(IDocument document) =>
    [
        .. document
            .QuerySelectorAll("link[rel~='alternate' i][href]:not([rel~='stylesheet' i])")
            .Take(MaxTags)
            .Select(link => new AlternateLink(
                link.GetAttribute("href")!,
                MetadataText.Clean(link.GetAttribute("hreflang")),
                MetadataText.Clean(link.GetAttribute("type")),
                MetadataText.Clean(link.GetAttribute("title"))))
    ];

    private static IReadOnlyList<PageHeading> HeadingsOf(IDocument document, CancellationToken cancellationToken)
    {
        return
        [
            .. document
                .Elements(cancellationToken)
                .Where(IsHeading)
                .Select(heading => (Level: heading.LocalName[1] - '0', Text: TextOf(heading)))
                .Where(heading => heading.Text is not null)
                .Take(MaxHeadings)
                .Select(heading => new PageHeading(heading.Level, heading.Text!))
        ];

        // No further than that, since headings can lie in each other
        string? TextOf(IElement heading) =>
            MetadataText.Clean(SpacedText.StartOf(heading, MaxHeadingLength, cancellationToken));
    }

    private static bool IsHeading(IElement element) =>
        element.LocalName is "h1" or "h2" or "h3" or "h4" or "h5" or "h6";

    private static string? ValueOf(IReadOnlyList<JsonElement> jsonLd, string name) =>
        jsonLd
            .Where(item => item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            .Select(item => MetadataText.Clean(item.GetProperty(name).GetString()))
            .FirstOrDefault();

    private static string? AuthorOf(IReadOnlyList<JsonElement> jsonLd) =>
        jsonLd
            .Where(item => item.TryGetProperty("author", out _))
            .Select(item => NameOf(item.GetProperty("author")))
            .FirstOrDefault(name => name is not null);

    private static string? NameOf(JsonElement author) =>
        author.ValueKind switch
        {
            JsonValueKind.String => MetadataText.Clean(author.GetString()),

            JsonValueKind.Array when author.GetArrayLength() > 0 => NameOf(author[0]),

            JsonValueKind.Object when author.TryGetProperty("name", out var name) => NameOf(name),

            _ => null
        };
}
