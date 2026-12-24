using System.Net;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

/// <summary>An entry of `RefusedAddresses`: one address, or a network as `203.0.113.0/24`.</summary>
internal static class RefusedNetwork
{
    public static IPNetwork? Parse(string entry)
    {
        var text = entry.Trim();
        if (IPAddress.TryParse(text, out var address)) return IPNetwork.Parse($"{address}/{BitsOf(address)}");

        return IPNetwork.TryParse(text, out var network)
            ? network
            : null;
    }

    private static int BitsOf(IPAddress address) => address.GetAddressBytes().Length * 8;
}
