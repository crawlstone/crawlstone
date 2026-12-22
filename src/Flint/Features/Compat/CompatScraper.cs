using Flint.Features.Activity;
using Flint.Features.Compat.Requests;
using Flint.Features.Compat.Responses;
using Flint.Features.Scraping;
using Flint.Features.Scraping.Requests;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Compat;

/// <summary>Translates both ways; the scrape itself is the same one the native API runs.</summary>
internal sealed class CompatScraper(IScraper scraper, CompatOptionsMapper options, RequestLog log) : ICompatScraper
{
    private const string NoOptions = "{}";

    public async Task<CompatScrapeResponse> ScrapeAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var sent = await CompatJson.ReadBodyAsync<CompatScrapeRequest>(request, cancellationToken);
        var url = UrlOf(sent);

        return await log.RecordAsync(RequestKind.Scrape, caller, async entry =>
        {
            // The scraper describes it whole, but never sees one that is refused before
            entry.Describe(url, NoOptions);

            return await ScrapeAsync(sent, url, new CompatDocuments(request), caller, cancellationToken);
        });
    }

    private async Task<CompatScrapeResponse> ScrapeAsync(
        CompatScrapeRequest sent, Uri url, CompatDocuments documents, Caller caller,
        CancellationToken cancellationToken)
    {
        var mapped = await TranslatedAsync(() => options.MapAsync(sent, url, cancellationToken));
        var result = await TranslatedAsync(
            () => scraper.ScrapeAsync(mapped.Options.For(url), caller, cancellationToken));
        var document = documents.Of(result, sent.Url!, mapped.Warnings);

        return new CompatScrapeResponse(Success: true, document);
    }

    private static Uri UrlOf(CompatScrapeRequest sent)
    {
        if (string.IsNullOrWhiteSpace(sent.Url)) throw CompatRefusals.Of("url", "`url` is required.");

        return Uri.TryCreate(sent.Url, UriKind.RelativeOrAbsolute, out var url)
            ? TargetUrl.Complete(url)
            : throw CompatRefusals.Of("url", "The URL is not a web address.");
    }

    // The scraper's refusals name its own fields
    private static async Task<T> TranslatedAsync<T>(Func<Task<T>> step)
    {
        try
        {
            return await step();
        }
        catch (FlintException refusal) when (refusal.Error.Details is not null)
        {
            throw CompatRefusals.Translate(refusal);
        }
    }
}
