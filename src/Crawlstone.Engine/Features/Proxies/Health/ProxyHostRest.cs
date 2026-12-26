namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>
/// A site that refused a proxy, through which other sites may still be fetched.
/// </summary>
/// <param name="Id">The proxy id and the host, see <see cref="Of"/>.</param>
/// <param name="ProxyId">The id of the refused proxy.</param>
/// <param name="Host">The host of the site.</param>
/// <param name="Until">When the site is fetched through the proxy again.</param>
public sealed record ProxyHostRest(string Id, Guid ProxyId, string Host, DateTimeOffset Until)
{
    /// <summary>
    /// Creates the rest with the id that stands for this proxy and host.
    /// </summary>
    public static ProxyHostRest Of(Guid proxyId, string host, DateTimeOffset until) =>
        new($"{proxyId:N}:{host}", proxyId, host, until);
}
