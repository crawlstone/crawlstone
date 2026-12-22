using System.Buffers;
using System.Text;

namespace Flint.Features.Scraping.Requests;

internal static class HeaderRules
{
    private const int MaxHeaders = 50;

    private const int MaxBytes = 8 * 1_024;

    // They describe the connection, which is Flint's
    private static readonly HashSet<string> Reserved =
        new(["Host", "Content-Length", "Connection", "Transfer-Encoding"], StringComparer.OrdinalIgnoreCase);

    // A token of RFC 9110
    private static readonly SearchValues<char> NameCharacters =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ");

    // Never quotes a value, which may be the caller's secret
    public static string? ProblemOf(IReadOnlyDictionary<string, string> headers)
    {
        if (headers.Count > MaxHeaders) return $"There can be up to {MaxHeaders} headers.";
        if (!headers.Keys.All(IsName)) return "A header name holds a character it can't have.";
        if (headers.Keys.FirstOrDefault(IsReserved) is { } reserved) return $"Flint sets `{reserved}` itself.";
        if (!headers.Values.All(IsValue))
            return "A header value can't be null, and it can hold ASCII only, without a line break or a tab.";

        return headers.Sum(SizeOf) > MaxBytes
            ? $"All headers together can have up to {MaxBytes / 1_024} KB."
            : null;
    }

    private static bool IsName(string name) => name.Length > 0 && !name.AsSpan().ContainsAnyExcept(NameCharacters);

    // Sites read other characters each in their own way, so what arrives is not what the caller wrote
    private static bool IsValue(string? value) =>
        value is not null && value.All(character => char.IsAscii(character) && !char.IsControl(character));

    private static bool IsReserved(string name) =>
        Reserved.Contains(name) || name.StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase);

    private static int SizeOf(KeyValuePair<string, string> header) =>
        Encoding.UTF8.GetByteCount(header.Key) + Encoding.UTF8.GetByteCount(header.Value);
}
