namespace Crawlstone.Engine.Proxies;

/// <summary>
/// Tells pages that offer a proxy whether there is one.
/// </summary>
public interface IProxyPresence
{
    /// <summary>
    /// Whether a page can go through a proxy at all, also while each of them rests.
    /// </summary>
    Task<bool> HasProxiesAsync(CancellationToken cancellationToken);
}
