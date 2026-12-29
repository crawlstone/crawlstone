using System.Text;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using AngleSharp.Html.Parser;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Content.Encodings;

/// <summary>
/// Decodes a body by its BOM, header charset or meta tag, else as UTF-8 if valid, else windows-1252.
/// </summary>
public static partial class TextDecoder
{
    private const int MetaBytes = 1_024;

    private const int Windows1252 = 1252;

    private const int Korean = 949;

    static TextDecoder() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static string Decode(FetchedPage source)
    {
        var body = source.Body;

        // A browser serializes its DOM in UTF-8, whatever the page's <meta> still claims
        if (source.IsRendered) return Encoding.UTF8.GetString(Unmarked(body, Encoding.UTF8));

        if (EncodingOfMark(body) is { } marked) return marked.GetString(Unmarked(body, marked));

        // The header's label is read here first: browsers take `iso-8859-1` for windows-1252
        var encoding = Named(CharsetOf(source.ContentType))
            ?? source.DeclaredEncoding
            ?? NamedByMeta(body)
            ?? Guessed(body);
        return encoding.GetString(body);
    }

    private static ReadOnlySpan<byte> Unmarked(byte[] body, Encoding encoding)
    {
        var mark = encoding.Preamble;

        return body.AsSpan().StartsWith(mark)
            ? body.AsSpan(mark.Length)
            : body;
    }

    private static Encoding? EncodingOfMark(byte[] body)
    {
        var bytes = body.AsSpan();
        if (bytes.StartsWith(Encoding.UTF8.Preamble)) return Encoding.UTF8;
        if (bytes.StartsWith(Encoding.Unicode.Preamble)) return Encoding.Unicode;

        return bytes.StartsWith(Encoding.BigEndianUnicode.Preamble)
            ? Encoding.BigEndianUnicode
            : null;
    }

    private static string? CharsetOf(string? contentType) =>
        contentType?
            .Split(';')
            .Select(part => part.Trim())
            .Where(part => part.StartsWith("charset=", StringComparison.OrdinalIgnoreCase))
            .Select(part => part["charset=".Length..])
            .FirstOrDefault();

    // The labels browsers read differently from .NET; an unknown name counts as missing
    private static Encoding? Named(string? label)
    {
        var name = label?.Trim(' ', '"', '\'').ToLowerInvariant();
        if (string.IsNullOrEmpty(name)) return null;

        try
        {
            return name switch
            {
                "utf8" => Encoding.UTF8,
                "x-gbk" => Encoding.GetEncoding("gb18030"),
                "windows-949" => Encoding.GetEncoding(Korean),
                "windows-31j" or "ms932" => Encoding.GetEncoding("shift_jis"),
                ['c', 'p', '1', '2', '5', _] => Encoding.GetEncoding("windows-" + name[2..]),
                _ => AsBrowsersRead(Encoding.GetEncoding(name))
            };
        }
        // .NET knows some names it refuses to decode, such as `utf-7`
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    // They take the larger set of characters for each of these, whatever alias names it
    private static Encoding AsBrowsersRead(Encoding encoding) =>
        encoding.WebName switch
        {
            "iso-8859-1" or "us-ascii" => Encoding.GetEncoding(Windows1252),
            "iso-8859-9" => Encoding.GetEncoding("windows-1254"),
            "gb2312" => Encoding.GetEncoding("gb18030"),
            "euc-kr" => Encoding.GetEncoding(Korean),
            _ => encoding
        };

    private static Encoding? NamedByMeta(byte[] body)
    {
        var start = Encoding.Latin1.GetString(body, 0, Math.Min(body.Length, MetaBytes));
        var document = new HtmlParser().ParseDocument(start);

        var label = document
            .QuerySelectorAll("meta")
            .Select(meta => meta.GetAttribute("charset") ?? CharsetOfPragma(meta))
            .FirstOrDefault(found => found is not null);
        var encoding = Named(label ?? XmlDeclaration().Match(start).Groups[1].Value);

        // Bytes that could be read to find the tag are no UTF-16, whatever it says
        return encoding?.CodePage is 1200 or 1201
            ? Encoding.UTF8
            : encoding;
    }

    // `<?xml version="1.0" encoding="windows-1251"?>`, where feeds say it
    [GeneratedRegex("""^\s*<\?xml\s[^>]*?\bencoding\s*=\s*["']([^"'<>]+)["']""")]
    private static partial Regex XmlDeclaration();

    private static string? CharsetOfPragma(AngleSharp.Dom.IElement meta) =>
        string.Equals(meta.GetAttribute("http-equiv"), "content-type", StringComparison.OrdinalIgnoreCase)
            ? CharsetOf(meta.GetAttribute("content"))
            : null;

    private static Encoding Guessed(byte[] body) =>
        Utf8.IsValid(body)
            ? Encoding.UTF8
            : Encoding.GetEncoding(Windows1252);
}
