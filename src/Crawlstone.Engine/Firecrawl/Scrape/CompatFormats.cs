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
        if (!FormatRequestConverter.Names.Contains(sent.Name)) throw Unsupported(sent);

        var format = CompatJson.Read<FormatRequest>(sent.Json, sent.Path);
        return format is ScreenshotFormat screenshot
            ? Readable(screenshot, sent.Json)
            : format;
    }

    private static ScreenshotFormat FullPage() =>
        new()
        {
            FullPage = true
        };

    // Firecrawl takes a quality for a png, where it means nothing. Without a format it asks for a jpeg
    private static ScreenshotFormat Readable(ScreenshotFormat screenshot, JsonElement sent)
    {
        if (screenshot is { Quality: null } or { Format: ImageFormat.Jpeg }) return screenshot;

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
