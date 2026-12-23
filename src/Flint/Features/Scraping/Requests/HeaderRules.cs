using System.Buffers;
using System.Text;

namespace Flint.Features.Scraping.Requests;

internal static class HeaderRules
{
    private const int MaxHeaders = 50;

    private const int MaxBytes = 8 * 1_024;

    private const int MaxQuoted = 50;

    // They describe the connection, which is Flint's
    private static readonly HashSet<string> Reserved =
        new(["Host", "Content-Length", "Connection", "Transfer-Encoding"], StringComparer.OrdinalIgnoreCase);

    // A token of RFC 9110
    private static readonly SearchValues<char> NameCharacters =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ");

    // Names the header, and never quotes a value, which may be the caller's secret
    public static string? ProblemOf(IReadOnlyDictionary<string, string> headers)
    {
        if (headers.Count > MaxHeaders) return $"There can be up to {MaxHeaders} headers.";
        if (headers.Keys.FirstOrDefault(name => !IsName(name)) is { } broken) return ProblemOfName(broken);
        if (headers.Keys.FirstOrDefault(IsReserved) is { } reserved) return $"Flint sets `{reserved}` itself.";
        if (headers.Keys.FirstOrDefault(name => !IsValue(headers[name])) is { } name)
            return $"The value of the header `{Quoted(name)}` can't be null, and it can hold ASCII only, without a "
                + "line break or a tab.";

        return headers.Sum(SizeOf) > MaxBytes
            ? $"All headers together can have up to {MaxBytes / 1_024} KB."
            : null;
    }

    private static string ProblemOfName(string name) =>
        Quoted(name) is { Length: > 0 } quoted
            ? $"The header name that begins with `{quoted}` can hold only ASCII letters, digits and signs such as `-`."
            : "A header needs a name of ASCII letters, digits and signs such as `-`.";

    /// <summary>
    /// As much of a name as may be told or stored. A whole line in the place of the name brings its value along, so it
    /// ends with the first character no name can hold.
    /// </summary>
    public static string Quoted(string name)
    {
        var end = name.AsSpan().IndexOfAnyExcept(NameCharacters);
        var quoted = end < 0 ? name : name[..end];

        return quoted[..Math.Min(quoted.Length, MaxQuoted)];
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
