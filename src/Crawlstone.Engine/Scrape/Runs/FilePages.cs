using Crawlstone.Engine.Content.Encodings;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Scrape.Runs;

// Makes a file a caller sent into the page a site would have answered with
internal static class FilePages
{
    private const string Unsupported =
        "Crawlstone can't read this type of file. It reads PDF, DOCX, XLSX, PPTX, HTML, CSV, text, Markdown, "
        + "JSON and XML.";

    private const string OldOffice =
        "The file is protected with a password or of an old Office format, Crawlstone reads "
        + "PDF, DOCX, XLSX and PPTX.";

    public static async Task<ObtainedPage> ReadAsync(UploadedFile file, CancellationToken cancellationToken)
    {
        var body = await BodyOf(file, cancellationToken);
        var page = PageOf(file, body);
        EnsureReadable(page);

        var outcome = new FetchOutcome(page, FetchRung.Http, Attempts: []);
        return new ObtainedPage(outcome, CacheStatus.Bypass);
    }

    private static async Task<byte[]> BodyOf(UploadedFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.Open();
        var body = new byte[stream.Length];
        await stream.ReadExactlyAsync(body, cancellationToken);

        return body;
    }

    private static FetchedPage PageOf(UploadedFile file, byte[] body) =>
        new(
            RequestedUrl: UploadedFile.Address,
            FinalUrl: UploadedFile.Address,
            StatusCode: StatusCodes.Status200OK,
            ContentType: file.ContentType,
            Headers: new Dictionary<string, string>(),
            Body: body,
            DeclaredEncoding: null,
            IsRendered: false,
            Screenshot: null,
            Actions: null
        );

    private static void EnsureReadable(FetchedPage page)
    {
        var problem = ContentSniffer.KindOf(page) switch
        {
            DocumentKind.Unsupported => Unsupported,
            DocumentKind.OldOffice => OldOffice,
            _ => null
        };

        if (problem is not null)
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.UnsupportedFile, problem));
    }
}
