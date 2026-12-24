using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Scraping;

public sealed class FormatRequestConverter() : TaggedConverter<FormatRequest>(Types)
{
    private static readonly Dictionary<string, Type> Types =
        new(StringComparer.Ordinal)
        {
            ["markdown"] = typeof(MarkdownFormat),
            ["html"] = typeof(HtmlFormat),
            ["rawHtml"] = typeof(RawHtmlFormat),
            ["links"] = typeof(LinksFormat),
            ["images"] = typeof(ImagesFormat),
            ["screenshot"] = typeof(ScreenshotFormat),
            ["json"] = typeof(JsonFormat),
            ["summary"] = typeof(SummaryFormat)
        };

    internal static IEnumerable<string> Names => Types.Keys;

    protected override bool AcceptsName => true;
}
