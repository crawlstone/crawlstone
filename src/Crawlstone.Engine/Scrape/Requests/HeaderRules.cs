using System.Text;
using Crawlstone.Engine.Infrastructure.Http;

namespace Crawlstone.Engine.Scrape.Requests;

internal static class HeaderRules
{
    private const int MaxHeaders = 50;

    private const int MaxBytes = 8 * 1_024;

    // They describe the connection, which is Crawlstone's
    private static readonly HashSet<string> Reserved =
        new(["Host", "Content-Length", "Connection", "Transfer-Encoding"], StringComparer.OrdinalIgnoreCase);

    // Names the header, and never quotes a value, which may be the caller's secret
    public static string? ProblemOf(IReadOnlyDictionary<string, string> headers)
    {
        if (headers.Count > MaxHeaders) return $"There can be up to {MaxHeaders} headers.";
        if (headers.Keys.FirstOrDefault(name => !CallerNames.IsOfHeader(name)) is { } broken)
            return ProblemOfName(broken);
        if (TwiceIn(headers.Keys) is { } twice) return $"The header `{Quoted(twice)}` is there twice.";
        if (headers.Keys.FirstOrDefault(IsReserved) is { } reserved) return $"Crawlstone sets `{reserved}` itself.";
        if (headers.Keys.FirstOrDefault(name => !IsValue(headers[name])) is { } name)
            return $"The value of the header `{Quoted(name)}` can't be null, and it can hold ASCII only, without a "
                + "line break or a tab.";

        return headers.Sum(SizeOf) > MaxBytes
            ? $"All headers together can have up to {MaxBytes / 1_024} KB."
            : null;
    }

    // JSON tells `Cookie` and `cookie` apart, a site doesn't
    private static string? TwiceIn(IEnumerable<string> names) =>
        names
            .CountBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Where(name => name.Value > 1)
            .Select(name => name.Key)
            .FirstOrDefault();

    private static string ProblemOfName(string name) =>
        Quoted(name) is { Length: > 0 } quoted
            ? $"The header name that begins with `{quoted}` can hold only ASCII letters, digits and signs such as `-`."
            : "A header needs a name of ASCII letters, digits and signs such as `-`.";

    // As much of a name as may be told or stored
    public static string Quoted(string name) => CallerNames.Quoted(name);

    // Sites read other characters each in their own way, so what arrives is not what the caller wrote
    private static bool IsValue(string? value) =>
        value is not null && value.All(character => char.IsAscii(character) && !char.IsControl(character));

    // Never a name no header can have, behind which a value may stand
    public static bool IsReserved(string name) =>
        CallerNames.IsOfHeader(name)
        && (Reserved.Contains(name) || name.StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase));

    private static int SizeOf(KeyValuePair<string, string> header) =>
        Encoding.UTF8.GetByteCount(header.Key) + Encoding.UTF8.GetByteCount(header.Value);
}
