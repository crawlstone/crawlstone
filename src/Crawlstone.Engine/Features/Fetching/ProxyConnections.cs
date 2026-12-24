using Crawlstone.Engine.Features.Fetching.Addresses;
using Crawlstone.Engine.Features.Proxies;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>Turns a stored proxy into what a connection needs.</summary>
internal sealed class ProxyConnections(ProxySecrets secrets, IOptionsMonitor<ProxiesOptions> options)
{
    /// <summary>The proxy with its password in clear, for as long as one page needs it.</summary>
    public EgressProxy To(ProxyEndpoint proxy)
    {
        var address = new UriBuilder(proxy.Scheme.ToString().ToLowerInvariant(), proxy.Host, proxy.Port).Uri;

        return new EgressProxy(address, proxy.User, secrets.Unprotect(proxy.PasswordProtected))
        {
            Id = proxy.Id,
            MayBePrivate = IsAllowed(proxy)
        };
    }

    private bool IsAllowed(ProxyEndpoint proxy) =>
        HostName.Parse(proxy.Host) is { } host
        && options.CurrentValue.AllowedPrivateHosts
            .Select(AllowedHost.Parse)
            .Any(allowed => allowed?.Matches(host, proxy.Port) is true);
}
