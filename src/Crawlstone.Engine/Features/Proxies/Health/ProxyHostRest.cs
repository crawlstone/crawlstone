namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>A site that refused a proxy, which other sites may still be fetched through.</summary>
public sealed record ProxyHostRest(string Id, Guid ProxyId, string Host, DateTimeOffset Until)
{
    public static ProxyHostRest Of(Guid proxyId, string host, DateTimeOffset until) =>
        new($"{proxyId:N}:{host}", proxyId, host, until);
}
