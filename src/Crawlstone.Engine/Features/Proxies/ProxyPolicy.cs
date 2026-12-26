namespace Crawlstone.Engine.Features.Proxies;

/// <summary>
/// When pages go through a proxy.
/// </summary>
public enum ProxyPolicy
{
    /// <summary>
    /// Only where a site refuses Crawlstone or can't be reached.
    /// </summary>
    Blocked,
    /// <summary>
    /// Every page goes through a proxy, unless its request says otherwise.
    /// </summary>
    Always,
    /// <summary>
    /// No page goes through a proxy.
    /// </summary>
    Never
}
