using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Settings.Options;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Scrape.Files;

// Turns the pictures and PDFs of a page into files a caller can fetch for a while
internal sealed class ResultFiles(
    IDocumentStore store, IBlobStore blobs, IOptionsMonitor<RetentionOptions> retention, TimeProvider time)
{
    private const string Pdf = "application/pdf";

    public async Task<PageFiles> SaveAsync(FetchedPage page, CancellationToken cancellationToken)
    {
        if (page.Screenshot is null && page.Actions is null) return PageFiles.None;

        var expiresAt = time.GetUtcNow().AddHours(retention.CurrentValue.FileHours);
        await using var session = store.LightweightSession();
        var screenshot = page.Screenshot is null
            ? null
            : await SaveAsync(session, page.Screenshot, expiresAt, cancellationToken);

        var actions = page.Actions is null
            ? null
            : await SaveAsync(session, page.Actions, expiresAt, cancellationToken);

        await session.SaveChangesAsync(cancellationToken);

        return new PageFiles(screenshot, actions);
    }

    private async Task<ActionOutputs> SaveAsync(
        IDocumentSession session, ActionResults results, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        var screenshots = new List<BlobLink>();
        foreach (var image in results.Screenshots)
        {
            screenshots.Add(await SaveAsync(session, image, expiresAt, cancellationToken));
        }

        var pdfs = new List<BlobLink>();
        foreach (var pdf in results.Pdfs)
        {
            pdfs.Add(await SaveAsync(session, pdf, Pdf, expiresAt, cancellationToken));
        }

        return new ActionOutputs
        {
            Screenshots = screenshots,
            Scrapes = [.. results.Scrapes.Select(scrape => new PageScrape(scrape.Url, scrape.Html))],
            Scripts = [.. results.Scripts.Select(script => new ScriptResult(script.Type, script.Value))],
            Pdfs = pdfs,
            Outcomes = results.Outcomes
        };
    }

    private Task<BlobLink> SaveAsync(
        IDocumentSession session, CapturedImage image, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        var type = image.Format switch
        {
            ImageFormat.Jpeg => "image/jpeg",
            ImageFormat.Webp => "image/webp",
            _ => "image/png"
        };

        return SaveAsync(session, image.Content, type, expiresAt, cancellationToken);
    }

    private async Task<BlobLink> SaveAsync(
        IDocumentSession session, byte[] content, string contentType, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(content, writable: false);
        var token = await blobs.SaveAsync(session, stream, contentType, expiresAt, cancellationToken);

        return new BlobLink(GetFileEndpoint.PathOf(token), expiresAt);
    }
}
