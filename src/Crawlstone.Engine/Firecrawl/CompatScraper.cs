using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Common.Errors;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Responses;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Security.Callers;

namespace Crawlstone.Engine.Firecrawl;

// Translates both ways; the scrape itself is the same one the native API runs
internal sealed class CompatScraper(IScraper scraper, CompatOptionsMapper options, RequestLog log) : ICompatScraper
{
    private const string NoOptions = "{}";

    public async Task<CompatScrapeResponse> ScrapeAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var sent = await CompatJson.ReadBodyAsync<CompatScrapeRequest>(request, cancellationToken);
        var url = CompatUrls.Of(sent.Url);

        return await log.RecordAsync(RequestKind.Scrape, caller, async entry =>
        {
            // The scraper describes it whole, but never sees one that is refused before
            entry.Describe(url, NoOptions);

            return await ScrapeAsync(sent, url, new CompatDocuments(request.Origin), caller, cancellationToken);
        });
    }

    private async Task<CompatScrapeResponse> ScrapeAsync(
        CompatScrapeRequest sent, Uri url, CompatDocuments documents, Caller caller,
        CancellationToken cancellationToken)
    {
        var mapped = await CompatRefusals.Translated(() => options.MapAsync(sent, url, cancellationToken));
        var result = await CompatRefusals.Translated(
            () => scraper.ScrapeAsync(mapped.Options.For(url), caller, cancellationToken));
        var document = documents.Of(result, sent.Url!, mapped.Warnings);

        return new CompatScrapeResponse(Success: true, document);
    }
}
