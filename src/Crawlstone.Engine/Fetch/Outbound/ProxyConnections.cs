using Crawlstone.Engine.Fetch.Addresses;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.ValueObjects;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Fetch.Outbound;

// Turns a stored proxy into what a connection needs
internal sealed class ProxyConnections(ProxySecrets secrets, IOptionsMonitor<ProxiesOptions> options)
{
    // The proxy with its password in clear, for as long as one page needs it
    public EgressProxy To(ProxyEndpoint proxy)
    {
        var address = new UriBuilder(proxy.Scheme.ToString().ToLowerInvariant(), proxy.Host, proxy.Port).Uri;

        return new EgressProxy(address, proxy.User, secrets.Unprotect(proxy.PasswordProtected))
        {
            Id = proxy.Id,
            Country = proxy.Country,
            MayBePrivate = IsAllowed(proxy)
        };
    }

    private bool IsAllowed(ProxyEndpoint proxy) =>
        HostName.Parse(proxy.Host) is { } host
        && options.CurrentValue.AllowedPrivateHosts
            .Select(AllowedHost.Parse)
            .Any(allowed => allowed?.Matches(host, proxy.Port) is true);
}
