using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;

namespace Crawlstone.Proxies.ValueObjects;

/// <summary>
/// The state of a proxy as a member reads it.
/// </summary>
public enum ProxyStatus
{
    Available,
    /// <summary>
    /// Nothing has shown yet whether the proxy works.
    /// </summary>
    NotTested,
    /// <summary>
    /// The last use of the proxy failed.
    /// </summary>
    Failing,
    /// <summary>
    /// The proxy is left unused for a while after failures.
    /// </summary>
    Resting,
    Disabled
}
