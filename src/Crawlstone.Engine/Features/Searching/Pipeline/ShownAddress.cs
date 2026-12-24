using System.Globalization;
using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Features.Searching.Pipeline;

/// <summary>A hit's normalized address with its host as people write it: `müller.at`, not `xn--mller-kva.at`.</summary>
internal static class ShownAddress
{
    private const string Punycode = "xn--";

    private static readonly IdnMapping Idn = new();

    public static string Of(Uri url)
    {
        var normalized = UrlNormalizer.Normalize(url);
        var host = new Uri(normalized).IdnHost;
        if (!host.Contains(Punycode, StringComparison.Ordinal) || UnicodeOf(host) is not { } readable)
            return normalized;

        var start = normalized.IndexOf(host, StringComparison.Ordinal);
        var shown = $"{normalized[..start]}{readable}{normalized[(start + host.Length)..]}";

        // Who opens it must come to the same site
        return Uri.TryCreate(shown, UriKind.Absolute, out var again) && again.IdnHost == host
            ? shown
            : normalized;
    }

    private static string? UnicodeOf(string host)
    {
        try
        {
            return Idn.GetUnicode(host);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
