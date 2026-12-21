using System.IO.Compression;
using Flint.Features.Fetching;

namespace Flint.Features.Content.Decoding;

// Magic bytes first, then the content type, then a look at the text
public static class ContentSniffer
{
    private const int LookedAt = 1_024;

    public static DocumentKind KindOf(FetchedPage source)
    {
        var body = source.Body.AsSpan();
        if (body.StartsWith("%PDF-"u8)) return DocumentKind.Pdf;
        if (body.StartsWith("PK\u0003\u0004"u8) && IsWordDocument(source.Body)) return DocumentKind.Docx;

        return KindOfType(MediaTypeOf(source.ContentType)) ?? KindOfText(source);
    }

    private static bool IsWordDocument(byte[] body)
    {
        try
        {
            using var zip = new ZipArchive(new MemoryStream(body), ZipArchiveMode.Read);
            return zip.GetEntry("word/document.xml") is not null;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static string MediaTypeOf(string? contentType) =>
        contentType is null
            ? ""
            : contentType.Split(';')[0].Trim().ToLowerInvariant();

    private static DocumentKind? KindOfType(string type) =>
        type switch
        {
            "text/html" or "application/xhtml+xml" => DocumentKind.Html,
            "application/json" or "text/json" => DocumentKind.Json,
            "application/xml" or "text/xml" => DocumentKind.Xml,
            "text/markdown" or "text/x-markdown" => DocumentKind.Markdown,
            "" or "application/octet-stream" => null,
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
