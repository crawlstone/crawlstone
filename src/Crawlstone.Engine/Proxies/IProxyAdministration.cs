using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.Imports;
using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Proxies;

/// <summary>
/// Lists and changes the proxies for the dashboard.
/// A refusal is a <see cref="Infrastructure.Errors.CrawlstoneException"/>.
/// </summary>
public interface IProxyAdministration
{
    /// <summary>
    /// Every proxy with its health, the oldest first.
    /// </summary>
    Task<IReadOnlyList<ProxyState>> ListAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Adds a proxy, which is used from now on and tested soon.
    /// </summary>
    /// <returns>The id of the new proxy.</returns>
    Task<Guid> AddAsync(ProxyDetails proxy, Caller by, CancellationToken cancellationToken);

    /// <summary>
    /// What an import of the list would do; adds nothing.
    /// </summary>
    Task<ProxyImport> PreviewAsync(ProxyList list, CancellationToken cancellationToken);

    /// <summary>
    /// Adds every proxy of the list that is right and new, all of them or, when that fails, none.
    /// </summary>
    Task<ProxyImport> ImportAsync(ProxyList list, Caller by, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the fields of a proxy.
    /// Without a password the proxy keeps its own, but only for the same scheme, address and user.
    /// </summary>
    /// <param name="seen">The proxy as the caller saw it.</param>
    /// <param name="proxy">The new fields.</param>
    /// <param name="by">Who asked for the change.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>
    /// <c>null</c> when done; when somebody else changed it, nothing is saved and this is the proxy as it is now.
    /// </returns>
    Task<ProxyEndpoint?> ChangeAsync(
        ProxyEndpoint seen, ProxyDetails proxy, Caller by, CancellationToken cancellationToken);

    /// <summary>
    /// Lets pages go through the proxy again and tests it soon.
    /// </summary>
    Task EnableAsync(Guid id, Caller by, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps the proxy, but no page goes through it from now on.
    /// </summary>
    Task DisableAsync(Guid id, Caller by, CancellationToken cancellationToken);

    /// <summary>
    /// Removes the proxy with its health for good.
    /// </summary>
    Task RemoveAsync(Guid id, Caller by, CancellationToken cancellationToken);

    /// <summary>
    /// Tests the proxy now; its outcome counts like that of any other use.
    /// </summary>
    Task<ProxyTest> TestAsync(Guid id, CancellationToken cancellationToken);
}
