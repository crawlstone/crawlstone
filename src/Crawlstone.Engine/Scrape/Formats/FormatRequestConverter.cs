using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Scrape.Formats;

public sealed class FormatRequestConverter() : TaggedConverter<FormatRequest>(Types)
{
    private static readonly Dictionary<string, Type> Types =
        new(StringComparer.Ordinal)
        {
            ["markdown"] = typeof(MarkdownFormat),
            ["html"] = typeof(HtmlFormat),
            ["rawHtml"] = typeof(RawHtmlFormat),
            ["rawBase64"] = typeof(RawBase64Format),
            ["links"] = typeof(LinksFormat),
            ["images"] = typeof(ImagesFormat),
            ["emails"] = typeof(EmailsFormat),
            ["phoneNumbers"] = typeof(PhoneNumbersFormat),
            ["attributes"] = typeof(AttributesFormat),
            ["screenshot"] = typeof(ScreenshotFormat),
            ["json"] = typeof(JsonFormat),
            ["summary"] = typeof(SummaryFormat),
            ["question"] = typeof(QuestionFormat),
            ["highlights"] = typeof(HighlightsFormat)
        };

    internal static IEnumerable<string> Names => Types.Keys;

    protected override bool AcceptsName => true;
}
