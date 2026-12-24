namespace Crawlstone.Engine.Features.Fetching.Http;

internal static class Origins
{
    /// <summary>Scheme, host and port, the scope of a robots.txt.</summary>
    public static string Of(Uri url)
    {
        var host = url.HostNameType is UriHostNameType.IPv6
            ? $"[{url.IdnHost}]"
            : url.IdnHost.TrimEnd('.').ToLowerInvariant();

        return $"{url.Scheme}://{host}:{url.Port}";
    }

    /// <summary>Whether the caller's headers follow a redirect: to the same origin, or its upgrade to https.</summary>
    public static bool KeepsHeaders(Uri from, Uri to) => Of(from) == Of(to) || IsUpgrade(from, to);

    private static bool IsUpgrade(Uri from, Uri to) =>
        from is { Scheme: "http", IsDefaultPort: true }
        && to is { Scheme: "https", IsDefaultPort: true }
        && string.Equals(from.IdnHost, to.IdnHost, StringComparison.OrdinalIgnoreCase);
}
