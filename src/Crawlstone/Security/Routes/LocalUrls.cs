using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Security.Routes;

/// <summary>
/// Where a sign-in may send the browser back to: a path on this host.
/// </summary>
public static class LocalUrls
{
    public const string Home = "/";

    // Two slashes, or a slash and a backslash, take a browser to another host
    public static bool IsLocal(string? url) =>
        url is ['/', ..] and not ['/', '/' or '\\', ..]
        && url.All(IsPrintableAscii);

    public static string LocalOrHome(string? url) =>
        IsLocal(url)
            ? url!
            : Home;

    // A control character can take a browser elsewhere, and Kestrel refuses a Location header with any non-ASCII one
    private static bool IsPrintableAscii(char character) => character is >= ' ' and <= '~';
}
