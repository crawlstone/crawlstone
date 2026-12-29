using System.Diagnostics;
using System.Text;
using Crawlstone.Engine.Content.Documents;
using Crawlstone.Engine.Content.Encodings;
using Crawlstone.Engine.Content.Markdown;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Content.Pipeline;

public sealed class ContentReader(
    IOptionsMonitor<ContentLimitsOptions> limits, TimeProvider time, ILogger<ContentReader> logger)
    : IContentReader, IDisposable
{
    public const int MaxBodyBytes = 20 * Megabyte;

    public const int MaxDocumentBytes = 50 * Megabyte;

    private const int Megabyte = 1024 * 1024;

    public static readonly TimeSpan PageTimeLimit = TimeSpan.FromSeconds(30);

    public static readonly TimeSpan DocumentTimeLimit = TimeSpan.FromSeconds(60);

    private const string OldOffice =
        "The file is protected with a password or of an old Office format, Crawlstone reads PDF, DOCX, XLSX and PPTX.";

    private readonly ReadingPlaces _places = new(limits, time, logger);

    private readonly DocumentProcess _documents = new(DocumentRuntime.Current, logger);

    public async Task<PageContent> ReadAsync(
        FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken)
    {
        var kind = ContentSniffer.KindOf(page);
        var isDocument = kind is DocumentKind.Pdf or DocumentKind.Docx or DocumentKind.Xlsx or DocumentKind.Pptx;
        if (page.Body.Length > MaxDocumentBytes) throw TooLarge(MaxDocumentBytes);
        if (isDocument && (needs is ContentNeeds.Bytes || options.Documents is { Parse: false, ReturnUnread: true }))
            return Unread(needs, NotToBeRead(kind));

        var request = new ContentRequest(options, needs);
        using var span = ContentTelemetry.Start(isDocument);

        try
        {
            if (!isDocument && page.Body.Length > MaxBodyBytes) throw TooLarge(MaxBodyBytes);

            return isDocument
                ? await _places.RunAsync(ReadDocumentAsync, DocumentTimeLimit, cancellationToken)
                : await _places.RunAsync(ReadPageAsync, PageTimeLimit, cancellationToken);
        }
        catch (CrawlstoneException exception) when (needs.HasFlag(ContentNeeds.Bytes) && IsOfPage(exception.Error))
        {
            return Unread(needs, exception.Error.Message);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            span?.SetStatus(ActivityStatusCode.Error);
            throw;
        }

        Task<PageContent> ReadPageAsync(CancellationToken token) =>
            Task.FromResult(ReadPage(page, kind, request, new PageBudget(token)));

        Task<PageContent> ReadDocumentAsync(CancellationToken token) =>
            this.ReadDocumentAsync(page, kind, request, new PageBudget(token));
    }

    private async Task<PageContent> ReadDocumentAsync(
        FetchedPage page, DocumentKind kind, ContentRequest request, PageBudget budget)
    {
        var options = request.Options.Documents;
        if (!options.Parse) throw Failed(ErrorCode.Unprocessable, NotToBeRead(kind));

        var maxPages = Math.Clamp(options.MaxPages ?? int.MaxValue, 1, limits.CurrentValue.MaxDocumentPages);
        var parts = (options.Pages ? DocumentParts.Pages : DocumentParts.None)
            | (options.PageMarkers ? DocumentParts.Marks : DocumentParts.None);
        var document = await _documents.ReadAsync(page.Body, kind, maxPages, budget.Token, parts);

        return Limited(DocumentContent.Read(page, document, request, budget), budget);
    }

    private PageContent ReadPage(FetchedPage page, DocumentKind kind, ContentRequest request, PageBudget budget)
    {
        if (kind == DocumentKind.OldOffice) throw Failed(ErrorCode.Unprocessable, OldOffice);
        if (kind == DocumentKind.Unsupported) throw Unreadable(page);

        // PostgreSQL takes no U+0000 in JSON, and no part of a page may hold one
        var text = TextDecoder.Decode(page).Replace("\0", "", StringComparison.Ordinal);
        var content = kind == DocumentKind.Html
            ? HtmlContent.Read(page, text, request, budget)
            : ReadText(kind, text, request.Needs, budget);

        return Limited(content, budget);
    }

    private static PageContent ReadText(DocumentKind kind, string text, ContentNeeds needs, PageBudget budget) =>
        new(
            Markdown: needs.HasFlag(ContentNeeds.Markdown) ? TextContent.MarkdownOf(kind, text) : null,
            Html: needs.HasFlag(ContentNeeds.Html) ? HtmlOf(text, budget) : null,
            RawHtml: needs.HasFlag(ContentNeeds.RawHtml) ? text : null,
            Links: [],
            Images: [],
            Metadata: new PageMetadata(),
            DiscoveredLinks: [],
            Warnings: [])
        {
            Emails = needs.HasFlag(ContentNeeds.Emails) ? ContactReader.Emails(text, budget) : [],
            PhoneNumbers = needs.HasFlag(ContentNeeds.PhoneNumbers) ? ContactReader.PhoneNumbers(text, budget) : []
        };

    private static string? HtmlOf(string text, PageBudget budget) =>
        budget.Written("HTML", writer => TextContent.WriteHtml(text, writer));

    private PageContent Limited(PageContent content, PageBudget budget)
    {
        var megabytes = limits.CurrentValue.MaxMarkdownMegabytes;
        var markdown = content.Markdown is { } written ? MarkdownText.Cut(written, megabytes * Megabyte) : null;
        if (markdown?.Length != content.Markdown?.Length) budget.Warn($"The Markdown was cut at {megabytes} MB.");

        var pages = content.Pages is { } read ? Limited(read, megabytes * Megabyte) : null;
        if (pages?.Count != content.Pages?.Count) budget.Warn($"The pages end at {megabytes} MB of Markdown.");

        return content with
        {
            Markdown = markdown,
            Pages = pages,
            Warnings = budget.Warnings
        };
    }

    // As many of the first ones as fit together
    private static List<DocumentPage> Limited(IReadOnlyList<DocumentPage> pages, long maxBytes) =>
    [
        .. pages.TakeWhile(page => (maxBytes -= Encoding.UTF8.GetByteCount(page.Markdown)) >= 0)
    ];

    // Whoever wants the bytes alone misses nothing
    private static PageContent Unread(ContentNeeds needs, string reason) =>
        new(
            Markdown: null,
            Html: null,
            RawHtml: null,
            Links: [],
            Images: [],
            Metadata: new PageMetadata(),
            DiscoveredLinks: [],
            Warnings: needs is ContentNeeds.Bytes ? [] : [reason])
        {
            IsUnread = true
        };

    // The others are about the request or the host
    private static bool IsOfPage(CrawlstoneError error) =>
        error.Code is ErrorCode.Unprocessable or ErrorCode.TooLarge or ErrorCode.Timeout;

    private static string NotToBeRead(DocumentKind kind) =>
        $"The page is a {NameOf(kind)}, which was not to be read.";

    private static CrawlstoneException TooLarge(int bytes) =>
        Failed(ErrorCode.TooLarge, $"The page is larger than {bytes / Megabyte} MB.");

    private static string NameOf(DocumentKind kind) =>
        kind switch
        {
            DocumentKind.Pdf => "PDF",
            DocumentKind.Xlsx => "Excel workbook",
            DocumentKind.Pptx => "PowerPoint presentation",
            _ => "Word document"
        };

    private static CrawlstoneException Unreadable(FetchedPage page) =>
        Failed(ErrorCode.Unprocessable, $"Crawlstone can't read content of type '{page.ContentType ?? "unknown"}'.");

    private static CrawlstoneException Failed(ErrorCode code, string message) =>
        new(new CrawlstoneError(code, message));

    public void Dispose() => _places.Dispose();
}
