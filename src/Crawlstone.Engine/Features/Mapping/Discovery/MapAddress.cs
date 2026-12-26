using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Features.Mapping.Discovery;

// How a map writes an address, and what makes two of them the same page
internal static class MapAddress
{
    public static Uri Of(Uri url, bool ignoreQuery)
    {
        var address = PageAddress.Of(url);

        return ignoreQuery && address.Query.Length > 0
            ? With(address, query: "")
            : address;
    }

    // Takes an address `Of` wrote; the order of the parameters doesn't tell two pages apart
    public static string KeyOf(Uri address)
    {
        if (!address.Query.Contains('&')) return UrlNormalizer.SamePageKey(address);

        var parameters = address.Query
            .TrimStart('?')
            .Split('&')
            .Order(StringComparer.Ordinal);

        return UrlNormalizer.SamePageKey(With(address, string.Join('&', parameters)));
    }

    private static Uri With(Uri url, string query)
    {
        var builder = new UriBuilder(url)
        {
            Query = query
        };

        return builder.Uri;
    }
}
