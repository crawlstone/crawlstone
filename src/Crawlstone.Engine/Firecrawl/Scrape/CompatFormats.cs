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
            ? Readable(screenshot)
            : format;
    }

    private static ScreenshotFormat FullPage() =>
        new()
        {
            FullPage = true
        };

    // Firecrawl takes a quality for a png, where it means nothing
    private static ScreenshotFormat Readable(ScreenshotFormat screenshot) =>
        screenshot.Format is ImageFormat.Jpeg
            ? screenshot
            : screenshot with
            {
                Quality = null
            };

    private static Exception Unsupported(NamedOption sent)
    {
        var known = string.Join(", ", FormatRequestConverter.Names);
        var name = CompatRefusals.Quote(sent.Name);

        return CompatRefusals.Of(sent.Path, $"Crawlstone does not support the format {name}. It has {known}.");
    }
}
