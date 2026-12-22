using System.Globalization;
using System.Resources;

namespace Flint.Features.Jobs.Crawling.Suffixes;

/// <summary>
/// Which hosts belong to one owner, by the public suffix list of https://publicsuffix.org (MPL 2.0), whose file lies
/// beside this one unchanged; a newer one replaces it.
/// </summary>
internal static class PublicSuffixes
{
    private const string Wildcard = "*.";

    private const string Exception = "!";

    private static readonly Lazy<HashSet<string>> Rules = new(Read);

    /// <summary>`example.co.uk` for `www.example.co.uk`; null for a suffix itself, an IP address and a single name.</summary>
    public static string? RegistrableDomainOf(Uri url)
    {
        if (url.HostNameType is not UriHostNameType.Dns) return null;

        var labels = url.IdnHost
            .TrimEnd('.')
            .ToLowerInvariant()
            .Split('.');
        var own = labels.Length - SuffixLengthOf(labels) - 1;

        return own < 0
            ? null
            : JoinFrom(labels, own);
    }

    // In labels. The longest rule wins, an exception wins over all, and without any the last label is the suffix
    private static int SuffixLengthOf(string[] labels)
    {
        for (var start = 0; start < labels.Length; start++)
        {
            var name = JoinFrom(labels, start);
            var length = labels.Length - start;

            if (Rules.Value.Contains(Exception + name)) return length - 1;
            if (Rules.Value.Contains(name)) return length;
            if (length > 1 && Rules.Value.Contains(Wildcard + JoinFrom(labels, start + 1))) return length;
        }

        return 1;
    }

    private static string JoinFrom(string[] labels, int start) => string.Join('.', labels[start..]);

    private static HashSet<string> Read()
    {
        var list = new ResourceManager(typeof(PublicSuffixes)).GetString("List", CultureInfo.InvariantCulture)!;
        var names = new IdnMapping();
        var rules = new HashSet<string>(StringComparer.Ordinal);

        foreach (var line in list.AsSpan().EnumerateLines())
        {
            var rule = line.Trim();
            if (rule.IsEmpty || rule.StartsWith("//")) continue;

            rules.Add(AsciiOf(rule.ToString(), names));
        }

        return rules;
    }

    // The list writes names as people read them, a host arrives in punycode
    private static string AsciiOf(string rule, IdnMapping names)
    {
        var mark = rule switch
        {
            ['!', ..] => Exception,
            ['*', '.', ..] => Wildcard,
            _ => ""
        };

        return mark + names.GetAscii(rule[mark.Length..]);
    }
}
