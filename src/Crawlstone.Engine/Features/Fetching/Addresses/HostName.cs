using System.Net;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

/// <summary>A host in its one spelling, so `EXAMPLE.com.`, `0x7f.1` and `１２７.0.0.1` can't pass for another.</summary>
internal sealed record HostName(string Name, IPAddress? Literal)
{
    /// <summary>The host of a URL, a connection or a setting; null when it is none.</summary>
    public static HostName? Parse(string host)
    {
        var bare = host.StartsWith('[') && host.EndsWith(']')
            ? host[1..^1]
            : host;

        if (IPAddress.TryParse(bare, out var address)) return OfLiteral(address);
        if (Uri.CheckHostName(bare) is not UriHostNameType.Dns) return null;
        if (!Uri.TryCreate($"{Uri.UriSchemeHttp}://{bare}/", UriKind.Absolute, out var url)) return null;

        // Only now, since a trailing dot or full-width digits hide an address from the first look
        var name = url.IdnHost.TrimEnd('.').ToLowerInvariant();

        return IPAddress.TryParse(name, out address)
            ? OfLiteral(address)
            : new HostName(name, null);
    }

    private static HostName OfLiteral(IPAddress address) => new(address.ToString(), address);
}
