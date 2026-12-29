using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// From a result of the scraper to Firecrawl's document, with files linked at the origin
internal sealed class CompatDocuments(string origin)
{
    // The source is the URL as the caller wrote it, by which clients find their pages again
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

    // A file the caller sent, which has a name and no address
    public CompatDocument OfFile(ScrapeResult result, string name, IReadOnlyList<string> warnings) =>
        Of(result, name, warnings) with
        {
            Metadata = CompatMetadata.OfFile(result, name)
        };

    // A page that could not be fetched: Firecrawl tells its address and nothing else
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
