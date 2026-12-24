using System.Globalization;

namespace Crawlstone.Engine.Features.Searching.Pipeline;

/// <summary>The domains a search is narrowed to or keeps out; one stands for its subdomains too.</summary>
internal static class Domains
{
    private static readonly IdnMapping Idn = new();

    /// <summary>The host name as URLs hold it, or null when the text is none.</summary>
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

    /// <summary>The operators engines understand. They ignore them at times, so the hits are filtered too.</summary>
    public static string Narrow(string query, IReadOnlyList<string> include, IReadOnlyList<string> exclude)
    {
        var sites = include.Select(domain => $"site:{domain}").ToList();
        var kept = sites.Count switch
        {
            0 => "",
            1 => $" {sites[0]}",
            _ => $" ({string.Join(" OR ", sites)})"
        };

        var left = string.Concat(exclude.Select(domain => $" -site:{domain}"));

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
