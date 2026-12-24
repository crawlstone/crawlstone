namespace Crawlstone.Engine.Features.Fetching.Gateway;

/// <summary>The header lines of an HTTP/1.1 message.</summary>
internal static class HeaderLines
{
    /// <summary>Null for a line that is no header, which two readers could take for different things.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>>? Parse(IEnumerable<string> lines)
    {
        var headers = new List<KeyValuePair<string, string>>();

        foreach (var line in lines.TakeWhile(line => line.Length > 0))
        {
            var colon = line.IndexOf(':');
            if (colon <= 0 || line.AsSpan(0, colon).ContainsAny(" \t\r\n")) return null;

            headers.Add(new(line[..colon], line[(colon + 1)..].Trim()));
        }

        return headers;
    }

    public static string Write(string start, IEnumerable<KeyValuePair<string, string>> headers) =>
        string.Concat([
            $"{start}\r\n",
            .. headers.Select(header => $"{header.Key}: {header.Value}\r\n"),
            "\r\n"
        ]);
}
