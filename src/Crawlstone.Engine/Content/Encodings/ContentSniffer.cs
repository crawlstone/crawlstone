using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Content.Encodings;

/// <summary>
/// Tells the kind of a body from its magic bytes, else its content type, else its text.
/// </summary>
public static class ContentSniffer
{
    private const int LookedAt = 1_024;

    private const string WordTypes = "application/vnd.openxmlformats-officedocument.wordprocessingml.";

    // Files of the old Office, and the new ones once they have a password
    private static ReadOnlySpan<byte> OldOffice => [0xd0, 0xcf, 0x11, 0xe0, 0xa1, 0xb1, 0x1a, 0xe1];

    // It is all text and begins like JSON
    private static ReadOnlySpan<byte> RichText => "{\\rtf"u8;

    public static DocumentKind KindOf(FetchedPage source)
    {
        var body = source.Body.AsSpan();
        if (body.StartsWith(OldOffice)) return DocumentKind.OldOffice;
        if (body.StartsWith(RichText)) return DocumentKind.Unsupported;
        if (IsZip(body) && OfficeKindOf(body) is { } office) return office;

        var type = MediaTypeOf(source.ContentType);
        if (IsPdf(body, type)) return DocumentKind.Pdf;

        // It is no document, or its body had said so; a sign-in page often comes in its place
        var kind = KindOfType(type) ?? KindOfText(source);
        return IsDocument(type) && kind != DocumentKind.Html
            ? DocumentKind.Unsupported
            : kind;
    }

    private static bool IsZip(ReadOnlySpan<byte> body) => body.StartsWith("PK\u0003\u0004"u8);

    // Readers take a PDF with a few bytes before it, but a page may write about the mark
    private static bool IsPdf(ReadOnlySpan<byte> body, string type)
    {
        var start = PdfStartOf(body);

        return start == 0 || (start > 0 && type is ("" or "application/pdf" or "application/octet-stream"));
    }

    private static int PdfStartOf(ReadOnlySpan<byte> body) =>
        body[..Math.Min(body.Length, LookedAt)].IndexOf("%PDF-"u8);

    // Names stand uncompressed in a zip, which may hold a million of them. The first counts: a file may hold another
    private static DocumentKind? OfficeKindOf(ReadOnlySpan<byte> body)
    {
        var word = PlaceOf(body, "word/document"u8);
        var excel = PlaceOf(body, "xl/workbook.xml"u8);
        var powerPoint = PlaceOf(body, "ppt/presentation.xml"u8);
        var first = Math.Min(word, Math.Min(excel, powerPoint));

        if (first == int.MaxValue) return null;
        if (first == word) return DocumentKind.Docx;

        return first == excel
            ? DocumentKind.Xlsx
            : DocumentKind.Pptx;
    }

    private static int PlaceOf(ReadOnlySpan<byte> body, ReadOnlySpan<byte> name) =>
        body.IndexOf(name) is >= 0 and var place
            ? place
            : int.MaxValue;

    private static bool IsDocument(string type) =>
        type is "application/pdf" or "application/msword" || type.StartsWith(WordTypes, StringComparison.Ordinal);

    // A header sent twice arrives as `text/html, text/html`, and some leave out the semicolon before the charset
    private static string MediaTypeOf(string? contentType) =>
        contentType is null
            ? ""
            : contentType.Trim().Split(';', ',', ' ')[0].ToLowerInvariant();

    private static DocumentKind? KindOfType(string type) =>
        type switch
        {
            "text/html" or "application/xhtml+xml" => DocumentKind.Html,
            "application/json" or "text/json" => DocumentKind.Json,
            "application/xml" or "text/xml" => DocumentKind.Xml,
            "text/markdown" or "text/x-markdown" => DocumentKind.Markdown,
            "" or "application/octet-stream" => null,
            _ when IsDocument(type) => null,
            _ when type.EndsWith("+json", StringComparison.Ordinal) => DocumentKind.Json,
            _ when type.EndsWith("+xml", StringComparison.Ordinal) => DocumentKind.Xml,
            _ when type.StartsWith("text/", StringComparison.Ordinal) => DocumentKind.Text,
            "application/javascript" or "application/x-javascript" => DocumentKind.Text,
            _ => DocumentKind.Unsupported
        };

    // A server that names no type, or only "bytes"
    private static DocumentKind KindOfText(FetchedPage source)
    {
        var start = TextDecoder.Decode(source with { Body = source.Body[..Math.Min(source.Body.Length, LookedAt)] });
        if (start.Contains('\0')) return DocumentKind.Unsupported;

        var text = start.TrimStart();
        if (text.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase)) return DocumentKind.Xml;
        if (text.StartsWith('<')) return DocumentKind.Html;

        return text.StartsWith('{') || text.StartsWith('[')
            ? DocumentKind.Json
            : DocumentKind.Text;
    }
}
