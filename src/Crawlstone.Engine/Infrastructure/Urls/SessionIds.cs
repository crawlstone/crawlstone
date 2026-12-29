using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Infrastructure.Urls;

// Takes session ids out of an address: a site that writes a new one into each link never ends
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

    // `sid` and `session_id` name other things too, as a talk, unless the value is one only a machine writes
    [GeneratedRegex(
        @"^(?:(?:phpsessid|jsessionid|aspsessionid\w*|cfid|cftoken)="
        + @"|(?:sid|sessionid|session_id)=(?:[0-9a-z]{16}|[0-9a-f]{8}-[0-9a-f]{4}-"
        + @"|(?-i:(?=[^&]*[a-z])(?=[^&]*[A-Z])(?=[^&]*[0-9])[\w,%-]{22})))",
        RegexOptions.IgnoreCase)]
    private static partial Regex Parameter();
}
