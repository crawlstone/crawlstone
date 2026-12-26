using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Tests.Fetch.Support;

public static class EgressProxies
{
    // The proxies of the tests listen on the loopback address, which their owner has allowed
    internal static EgressProxy At(Uri address, string? user = null, string? password = null) =>
        new(address, user, password)
        {
            MayBePrivate = true
        };
}
