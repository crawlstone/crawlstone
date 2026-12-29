using System.Globalization;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Exceptions;
using UglyToad.PdfPig.Tokens;

namespace Crawlstone.Engine.Content.Documents.Pdf;

/// <summary>
/// Reads a PDF with PdfPig, which a hostile file can crash: only <c>DocumentWorker</c> calls it.
/// </summary>
public static class PdfParser
{
    public static ParsedDocument Parse(byte[] body, int maxPages, DocumentParts parts = DocumentParts.None)
    {
        using var document = Open(body);
        var warnings = new List<string>();
        var count = Math.Min(document.NumberOfPages, maxPages);
        if (count < document.NumberOfPages)
            warnings.Add($"Only the first {count} of {document.NumberOfPages} pages were read.");

        var pages = PdfFurniture.Without(PagesOf(document, count, warnings));
        var style = new PdfStyle(pages);
        var html = HtmlOf(pages, style, parts.HasFlag(DocumentParts.Marks));
        if (html.Length == 0) warnings.Add("The PDF holds no text.");

        return new ParsedDocument(html, MetadataOf(document, count), warnings)
        {
            Pages = parts.HasFlag(DocumentParts.Pages) ? EachOf(pages, style, count) : null
        };
    }

    private static PdfDocument Open(byte[] body)
    {
        // Without clipped paths a table's rules would end where the page does not show them
        var options = new ParsingOptions
        {
            ClipPaths = true,
            FilterProvider = new PdfFilters(),
            SkipMissingFonts = true,
            UseLenientParsing = true
        };

        try
        {
            return PdfDocument.Open(body, options);
        }
        catch (PdfDocumentEncryptedException exception)
        {
            throw Unreadable("The PDF is protected with a password.", exception);
        }
    }

    private static List<PdfPage> PagesOf(PdfDocument document, int count, List<string> warnings)
    {
        var pages = new List<PdfPage>();
        var damaged = 0;

        for (var number = 1; number <= count; number++)
        {
            try
            {
                pages.Add(PdfPageReader.Read(document, number));
            }
            catch (Exception exception) when (exception is not (OutOfMemoryException or CrawlstoneException))
            {
                damaged++;
            }
        }

        if (damaged == count) throw Unreadable("The PDF is damaged, none of its pages can be read.");

        var scanned = pages.Count(page => page.IsScanned);
        if (scanned > 0 && scanned == pages.Count) throw Unreadable("The PDF holds only scanned images.");
        if (scanned > 0) warnings.Add($"{scanned} of {count} pages are scanned images without text.");
        if (damaged > 0) warnings.Add($"{damaged} of {count} pages are damaged and were left out.");

        return pages;
    }

    // Also those that are damaged or scanned, so that each has its place
    private static List<string> EachOf(IReadOnlyList<PdfPage> pages, PdfStyle style, int count)
    {
        var read = pages.ToDictionary(page => page.Number);

        return
        [
            .. Enumerable
                .Range(1, count)
                .Select(number => read.TryGetValue(number, out var page)
                    ? HtmlOf([page], style, hasMarks: false)
                    : "")
        ];
    }

    private static string HtmlOf(IReadOnlyList<PdfPage> pages, PdfStyle style, bool hasMarks)
    {
        var html = new DocumentHtml();
        var writer = new PdfWriter(style, html)
        {
            HasMarks = hasMarks
        };

        foreach (var page in pages)
        {
            writer.Write(page);
        }

        writer.End();
        return html.ToString();
    }

    private static PageMetadata MetadataOf(PdfDocument document, int pagesRead)
    {
        var information = document.Information;

        return new PageMetadata
        {
            Title = information.Title,
            Author = information.Author,
            Description = information.Subject,
            Keywords = information.Keywords,
            Language = LanguageOf(document),
            CreatedAt = Iso(information.GetCreatedDateTimeOffset()),
            ModifiedAt = Iso(information.GetModifiedDateTimeOffset()),
            PageCount = document.NumberOfPages,
            PagesRead = pagesRead
        };
    }

    private static string? LanguageOf(PdfDocument document) =>
        document.Structure.Catalog.CatalogDictionary.TryGet(NameToken.Lang, out var language)
            ? (language as StringToken)?.Data
            : null;

    private static string? Iso(DateTimeOffset? time) =>
        time?.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);

    private static CrawlstoneException Unreadable(string message, Exception? cause = null) =>
        new(new CrawlstoneError(ErrorCode.Unprocessable, message), cause);
}
