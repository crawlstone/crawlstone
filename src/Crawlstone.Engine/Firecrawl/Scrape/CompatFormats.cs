using System.Text.Json;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Scrape.Formats;

namespace Crawlstone.Engine.Firecrawl.Scrape;

internal static class CompatFormats
{
    private const string FullPageScreenshot = "screenshot@fullPage";

    // Without one Firecrawl returns markdown, also for an empty list; a repeated one asks for nothing new
    public static IReadOnlyList<FormatRequest> Of(IReadOnlyList<NamedOption> sent) =>
        sent is []
            ? [new MarkdownFormat()]
            : [.. sent.Select(Of).Distinct()];

    private static FormatRequest Of(NamedOption sent)
    {
        if (sent.Name is FullPageScreenshot) return FullPage();
        if (sent.Name is CompatQueryFormat.Name) return QueryOf(sent);
        if (!FormatRequestConverter.Names.Contains(sent.Name)) throw Unsupported(sent);

        return CompatJson.Read<FormatRequest>(sent.Json, sent.Path) switch
        {
            ScreenshotFormat screenshot => Readable(screenshot, sent.Json),
            LinksFormat links => new LinksFormat { IncludeText = links.IncludeText is true },
            ImagesFormat => ImagesOf(sent),
            var format => format
        };
    }

    // The bare name is refused for its missing prompt, as one of `question`
    private static FormatRequest QueryOf(NamedOption sent)
    {
        var query = sent.Json.ValueKind is JsonValueKind.Object
            ? CompatJson.Read<CompatQueryFormat>(sent.Json, sent.Path)
            : new CompatQueryFormat();

        return query.Format
            ?? throw CompatRefusals.Of(sent.Path, $"The `mode` of `{sent.Path}` is `freeform` or `directQuote`.");
    }

    // The bare name has no options
    private static ImagesFormat ImagesOf(NamedOption sent) =>
        sent.Json.ValueKind is JsonValueKind.Object
            ? CompatJson.Read<CompatImagesFormat>(sent.Json, sent.Path).Format
            : new CompatImagesFormat().Format;

    private static ScreenshotFormat FullPage() =>
        new()
        {
            FullPage = true
        };

    // Firecrawl takes a quality for a png, where it means nothing. Without a format it asks for a jpeg
    private static ScreenshotFormat Readable(ScreenshotFormat screenshot, JsonElement sent)
    {
        if (screenshot is { Quality: null } or { Format: not ImageFormat.Png }) return screenshot;

        var hasFormat = sent.TryGetProperty("format", out _);

        return screenshot with
        {
            Format = hasFormat ? screenshot.Format : ImageFormat.Jpeg,
            Quality = hasFormat ? null : screenshot.Quality
        };
    }

    private static Exception Unsupported(NamedOption sent)
    {
        var known = string.Join(", ", FormatRequestConverter.Names);
        var name = CompatRefusals.Quote(sent.Name);

        return CompatRefusals.Of(sent.Path, $"Crawlstone does not support the format {name}. It has {known}.");
    }
}
