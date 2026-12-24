using System.Net.Http.Headers;
using System.Text;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>What a Content-Type means for a fetch.</summary>
internal static class MediaTypes
{
    private static readonly string[] RefusedKinds = ["image/", "audio/", "video/", "font/"];

    // Archives and programs, which hold no page and no document
    private static readonly HashSet<string> RefusedTypes =
        new(
            [
                "application/zip", "application/x-zip-compressed", "application/gzip", "application/x-gzip",
                "application/x-tar", "application/x-7z-compressed", "application/vnd.rar",
                "application/x-rar-compressed", "application/x-bzip", "application/x-bzip2", "application/x-xz",
                "application/zstd", "application/java-archive", "application/wasm", "application/x-msdownload",
                "application/vnd.microsoft.portable-executable", "application/x-iso9660-image",
                "application/x-apple-diskimage", "application/vnd.android.package-archive",
                "application/vnd.debian.binary-package", "application/x-rpm", "application/x-shockwave-flash"
            ],
            StringComparer.OrdinalIgnoreCase);

    /// <summary>The type without its parameters, in lower case.</summary>
    public static string? Of(string? contentType)
    {
        var type = contentType?.Split(';', 2)[0].Trim().ToLowerInvariant();

        return string.IsNullOrEmpty(type)
            ? null
            : type;
    }

    public static bool IsHtml(string? contentType) => Of(contentType) is "text/html" or "application/xhtml+xml";

    public static bool IsText(string? contentType) =>
        Of(contentType) is { } type
        && (type.StartsWith("text/", StringComparison.Ordinal)
            || type is "application/xhtml+xml" or "application/json" or "application/xml"
            || type.EndsWith("+json", StringComparison.Ordinal)
            || type.EndsWith("+xml", StringComparison.Ordinal));

    /// <summary>Throws for a type that is neither a page nor a document, before its body is read.</summary>
    public static void EnsureReadable(string? contentType)
    {
        if (Of(contentType) is not { } type || !IsRefused(type)) return;

        throw new CrawlstoneException(new CrawlstoneError(
            ErrorCode.Unprocessable, $"The address answers with {type}, which is neither a page nor a document"));
    }

    private static bool IsRefused(string type) =>
        RefusedTypes.Contains(type)
        || RefusedKinds.Any(kind => type.StartsWith(kind, StringComparison.Ordinal));

    /// <summary>The charset the server declared, or null for none and for one nobody knows.</summary>
    public static Encoding? EncodingOf(string? contentType)
    {
        if (!MediaTypeHeaderValue.TryParse(contentType, out var parsed)) return null;
        if (parsed.CharSet?.Trim('"', '\'', ' ') is not { Length: > 0 } charset) return null;

        try
        {
            return Encoding.GetEncoding(charset);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
