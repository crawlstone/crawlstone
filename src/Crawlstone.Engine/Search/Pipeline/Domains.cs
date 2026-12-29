using System.Globalization;

namespace Crawlstone.Engine.Search.Pipeline;

// The domains a search is narrowed to or keeps out; one stands for its subdomains too
internal static class Domains
{
    // An engine cuts or refuses a query of many more
    private const int MaxOperators = 20;

    private static readonly IdnMapping Idn = new();

    // The host name as URLs hold it, or null when the text is none
    public static string? HostOf(string? domain)
    {
        var text = domain?.Trim().TrimEnd('.');
        if (string.IsNullOrEmpty(text) || Uri.CheckHostName(text) is not UriHostNameType.Dns) return null;

        try
        {
            return Idn.GetAscii(text).ToLowerInvariant();
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    // Engines ignore these operators at times, so the hits are filtered too
    public static string Narrow(string query, IReadOnlyList<string> include, IReadOnlyList<string> exclude)
    {
        var sites = include.Select(domain => $"site:{domain}").ToList();
        var kept = sites.Count switch
        {
            0 => "",
            1 => $" {sites[0]}",
            _ => $" ({string.Join(" OR ", sites)})"
        };

        var left = string.Concat(exclude.Take(MaxOperators).Select(domain => $" -site:{domain}"));

        return query + kept + left;
    }

    public static bool Allows(Uri url, IReadOnlyList<string> include, IReadOnlyList<string> exclude)
    {
        var isWanted = include.Count == 0 || include.Any(domain => Holds(domain, url.IdnHost));

        return isWanted && !exclude.Any(domain => Holds(domain, url.IdnHost));
    }

    private static bool Holds(string domain, string host) =>
        host.Equals(domain, StringComparison.OrdinalIgnoreCase)
        || host.EndsWith($".{domain}", StringComparison.OrdinalIgnoreCase);
}
