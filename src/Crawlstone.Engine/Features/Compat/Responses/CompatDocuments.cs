using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>From a result of the scraper to Firecrawl's document, with files linked at the origin.</summary>
internal sealed class CompatDocuments(string origin)
{
    /// <summary>The source is the URL as the caller wrote it, by which clients find their pages again.</summary>
    public CompatDocument Of(ScrapeResult result, string sourceUrl, IReadOnlyList<string> warnings) =>
        new()
        {
            Markdown = result.Markdown,
            Html = result.Html,
            RawHtml = result.RawHtml,
            Summary = result.Summary,
            Links = result.Links?.Select(link => link.Url).Distinct().ToList(),
            Images = result.Images?.Select(image => image.Url).Distinct().ToList(),
            Screenshot = LinkTo(result.Screenshot),
            Json = result.Json,
            Actions = OutputsOf(result.Actions),
            Metadata = CompatMetadata.Of(result, sourceUrl),
            Warning = Join([.. warnings, .. result.Warnings])
        };

    /// <summary>A page that could not be fetched: Firecrawl tells its address and nothing else.</summary>
    public static CompatDocument WithoutResult(string sourceUrl)
    {
        var metadata = new Dictionary<string, object>
        {
            ["sourceURL"] = sourceUrl
        };

        return new CompatDocument
        {
            Metadata = metadata
        };
    }

    private CompatActionOutputs? OutputsOf(ActionOutputs? outputs) =>
        outputs is null
            ? null
            : new CompatActionOutputs(
                Screenshots: [.. outputs.Screenshots.Select(LinkTo)!],
                Scrapes: outputs.Scrapes,
                JavascriptReturns: outputs.Scripts,
                Pdfs: [.. outputs.Pdfs.Select(LinkTo)!]);

    private string? LinkTo(BlobLink? blob) =>
        blob is null
            ? null
            : origin + blob.Url;

    // The SDK has room for one
    private static string? Join(IReadOnlyList<string> warnings) =>
        warnings is []
            ? null
            : string.Join(" ", warnings);
}
