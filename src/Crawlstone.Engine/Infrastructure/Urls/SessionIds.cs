using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Infrastructure.Urls;

/// <summary>Takes session ids out of an address: a site that writes a new one into each link never ends.</summary>
internal static partial class SessionIds
{
    public static Uri Without(Uri url)
    {
        var path = InPath().Replace(url.GetLeftPart(UriPartial.Path), "");

        var parameters = url.Query
            .TrimStart('?')
            .Split('&')
            .Where(parameter => !Parameter().IsMatch(parameter));
        var query = string.Join('&', parameters);

        return query.Length == 0
            ? new Uri(path + url.Fragment)
            : new Uri($"{path}?{query}{url.Fragment}");
    }

    [GeneratedRegex(";jsessionid=[^/;]*", RegexOptions.IgnoreCase)]
    private static partial Regex InPath();

    // `sid` names other things too, unless its value is one only a machine writes
    [GeneratedRegex(
        @"^(?:(?:phpsessid|jsessionid|aspsessionid\w*|sessionid|session_id|cfid|cftoken)=|sid=[0-9a-z]{16})",
        RegexOptions.IgnoreCase)]
    private static partial Regex Parameter();
}
