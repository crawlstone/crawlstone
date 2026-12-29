using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Parse;

// The scraper reads the file as if it had fetched it, with its slots, its limits and its models
internal sealed class CompatParser(IScraper scraper, CompatUploadReader uploads, RequestLog log) : ICompatParser
{
    private const string NoOptions = "{}";

    public async Task<CompatScrapeResponse> ParseAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var form = await uploads.ReadAsync(request, caller, cancellationToken);

        return await log.RecordAsync(RequestKind.Parse, caller, async entry =>
        {
            // The scraper describes it whole, but never sees one that is refused before
            form.File.Describe(entry, NoOptions);

            return await ParseAsync(form, new CompatDocuments(request.Origin), caller, cancellationToken);
        });
    }

    private async Task<CompatScrapeResponse> ParseAsync(
        CompatUpload form, CompatDocuments documents, Caller caller, CancellationToken cancellationToken)
    {
        var mapped = CompatParseMapper.Map(form.Options);
        var request = mapped.Options.For(UploadedFile.Address) with
        {
            File = form.File
        };

        var result = await CompatRefusals.Translated(
            () => scraper.ScrapeAsync(request, caller, cancellationToken));
        var document = documents.OfFile(result, form.File.Name, mapped.Warnings);

        return new CompatScrapeResponse(Success: true, document);
    }
}
