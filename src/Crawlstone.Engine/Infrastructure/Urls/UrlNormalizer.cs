using System.Globalization;
using System.Text;

namespace Crawlstone.Engine.Infrastructure.Urls;

/// <summary>
/// Writes each page in one spelling, for jobs, map results and the cache.
/// </summary>
public static class UrlNormalizer
{
    private const string Unreserved = "-._~";

    // System.Uri settles some paths only on a second reading, such as one that starts with a dot and ends in a space
    private const int Readings = 4;

    private static readonly HashSet<string> TrackingParameters =
        new(["gclid", "fbclid", "msclkid", "mc_eid"], StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The normalized form of an absolute http or https URL; normalizing it again changes nothing.
    /// </summary>
    /// <param name="url">The URL.</param>
    /// <exception cref="ArgumentException">The URL is relative or of another scheme.</exception>
    public static string Normalize(Uri url)
    {
        ThrowUnlessWeb(url);
        var normalized = Write(url);

        for (var reading = 1; reading < Readings; reading++)
        {
            var again = Write(new Uri(normalized));
            if (again == normalized) break;

            normalized = again;
        }

        return normalized;
    }
    private static string Write(Uri url) =>
        $"{url.Scheme}://{UserInfoOf(url)}{AuthorityOf(url)}{PathOf(url)}{QueryOf(url)}{FragmentOf(url)}";

    /// <summary>
    /// What counts as the same page within one job and in map results.
    /// <c>http</c> and <c>https</c>, <c>www.</c> and the bare host, and one trailing slash don't tell two URLs apart.
    /// </summary>
    public static string SamePageKey(Uri url)
    {
        url = new Uri(Normalize(url));
        var authority = AuthorityOf(url);
        var host = authority.StartsWith("www.", StringComparison.Ordinal)
            ? authority[4..]
            : authority;

        var path = PathOf(url);
        var trimmed = path.EndsWith('/')
            ? path[..^1]
            : path;

        return $"{UserInfoOf(url)}{host}{trimmed}{QueryOf(url)}{FragmentOf(url)}";
    }

    private static void ThrowUnlessWeb(Uri url)
    {
        if (!url.IsAbsoluteUri || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Only absolute http and https URLs have a normal form", nameof(url));
    }

    private static string UserInfoOf(Uri url) =>
        url.UserInfo.Length == 0
            ? ""
            : NormalizeEscapes(url.GetComponents(UriComponents.UserInfo, UriFormat.UriEscaped)) + "@";

    // IdnHost is the punycode form, without the brackets of an IPv6 address
    private static string AuthorityOf(Uri url)
    {
        var host = url.HostNameType is UriHostNameType.IPv6
            ? url.Host.ToLowerInvariant()
            : url.IdnHost.ToLowerInvariant();

        return url.IsDefaultPort
            ? host
            : $"{host}:{url.Port.ToString(CultureInfo.InvariantCulture)}";
    }

    // Decoding first, so a `%2E%2E` segment is resolved like the `..` it stands for
    private static string PathOf(Uri url)
    {
        var path = url.GetComponents(UriComponents.Path | UriComponents.KeepDelimiter, UriFormat.UriEscaped);

        return RemoveDotSegments(NormalizeEscapes(path));
    }

    private static string RemoveDotSegments(string path)
    {
        var segments = path.Split('/').Skip(1).ToList();
        var kept = new List<string>();

        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            var isDot = segment is "." or "..";
            if (segment is ".." && kept.Count > 0) kept.RemoveAt(kept.Count - 1);

            if (!isDot) kept.Add(segment);

            // A path that ends in a dot segment names a folder
            else if (index == segments.Count - 1) kept.Add("");
        }

        return "/" + string.Join('/', kept);
    }

    private static string QueryOf(Uri url)
    {
        var query = url.GetComponents(UriComponents.Query, UriFormat.UriEscaped);

        var parameters = NormalizeEscapes(query)
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(parameter => !IsTracking(parameter))
            .ToList();

        return parameters.Count == 0
            ? ""
            : "?" + string.Join('&', parameters);
    }

    private static bool IsTracking(string parameter)
    {
        var name = parameter.Split('=', 2)[0];

        return name.StartsWith("utm_", StringComparison.OrdinalIgnoreCase) || TrackingParameters.Contains(name);
    }

    // Only the fragments that route within a page keep their place
    private static string FragmentOf(Uri url)
    {
        var fragment = url.GetComponents(UriComponents.Fragment, UriFormat.UriEscaped);

        return fragment.StartsWith('!') || fragment.StartsWith('/')
            ? "#" + NormalizeEscapes(fragment)
            : "";
    }

    // Unreserved characters stand as themselves, every other escape is written with capitals
    private static string NormalizeEscapes(string text)
    {
        var result = new StringBuilder(text.Length);

        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] != '%')
            {
                result.Append(text[index]);
                continue;
            }

            if (!TryReadEscape(text, index, out var octet))
            {
                // A lone percent sign gets its escape, or a second pass would read it differently
                result.Append("%25");
                continue;
            }

            var character = (char)octet;
            if (char.IsAsciiLetterOrDigit(character) || Unreserved.Contains(character))
                result.Append(character);
            else
                result.Append('%').Append(octet.ToString("X2", CultureInfo.InvariantCulture));

            index += 2;
        }

        return result.ToString();
    }

    private static bool TryReadEscape(string text, int index, out byte octet)
    {
        octet = 0;

        return index + 2 < text.Length
            && byte.TryParse(text.AsSpan(index + 1, 2), NumberStyles.AllowHexSpecifier, null, out octet);
    }
}
