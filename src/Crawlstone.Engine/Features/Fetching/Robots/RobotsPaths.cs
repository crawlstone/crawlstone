using System.Globalization;
using System.Text;

namespace Crawlstone.Engine.Features.Fetching.Robots;

/// <summary>Writes paths and patterns with the same escapes, so they compare character by character.</summary>
internal static class RobotsPaths
{
    private const string Unreserved = "-._~";

    // In a URL `*` and `$` are characters like any other, which a pattern writes escaped
    public static string OfUrl(Uri url) =>
        Normalize(url.PathAndQuery)
            .Replace("*", "%2A", StringComparison.Ordinal)
            .Replace("$", "%24", StringComparison.Ordinal);

    // Only a `$` at the end is an anchor
    public static string OfPattern(string pattern)
    {
        var isAnchored = pattern.EndsWith('$');
        var body = isAnchored ? pattern[..^1] : pattern;
        var normalized = Normalize(body).Replace("$", "%24", StringComparison.Ordinal);

        return isAnchored
            ? normalized + "$"
            : normalized;
    }

    // Octets outside ASCII are escaped, escapes of unreserved characters undone, all others written with capitals
    private static string Normalize(string text)
    {
        var result = new StringBuilder(text.Length);
        var octets = Encoding.UTF8.GetBytes(text);

        for (var index = 0; index < octets.Length; index++)
        {
            var octet = octets[index];
            var isEscape = TryReadEscape(octets, index, out var escaped);
            if (isEscape) index += 2;

            if (isEscape && !IsUnreserved((char)escaped))
                AppendEscape(result, escaped);
            else if (isEscape)
                result.Append((char)escaped);
            else if (octet is > 0x20 and < 0x7F)
                result.Append((char)octet);
            else
                AppendEscape(result, octet);
        }

        return result.ToString();
    }

    private static bool TryReadEscape(byte[] octets, int index, out byte escaped)
    {
        escaped = 0;

        return octets[index] == '%'
            && index + 2 < octets.Length
            && byte.TryParse(octets.AsSpan(index + 1, 2), NumberStyles.AllowHexSpecifier, null, out escaped);
    }

    private static bool IsUnreserved(char character) =>
        char.IsAsciiLetterOrDigit(character) || Unreserved.Contains(character);

    private static void AppendEscape(StringBuilder result, byte octet) =>
        result.Append('%').Append(octet.ToString("X2", CultureInfo.InvariantCulture));
}
