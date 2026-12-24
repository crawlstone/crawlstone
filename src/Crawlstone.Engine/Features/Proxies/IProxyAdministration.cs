using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Features.Proxies.Importing;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Proxies;

/// <summary>What the dashboard asks of the proxies; `ProxyAdministration` says what each one does.</summary>
public interface IProxyAdministration
{
    Task<IReadOnlyList<ProxyState>> ListAsync(CancellationToken cancellationToken);

    Task<Guid> AddAsync(ProxyDetails proxy, Caller by, CancellationToken cancellationToken);

    Task<ProxyImport> PreviewAsync(ProxyList list, CancellationToken cancellationToken);

    Task<ProxyImport> ImportAsync(ProxyList list, Caller by, CancellationToken cancellationToken);

    Task<ProxyEndpoint?> ChangeAsync(
        ProxyEndpoint seen, ProxyDetails proxy, Caller by, CancellationToken cancellationToken);

    Task EnableAsync(Guid id, Caller by, CancellationToken cancellationToken);

    Task DisableAsync(Guid id, Caller by, CancellationToken cancellationToken);

    Task RemoveAsync(Guid id, Caller by, CancellationToken cancellationToken);

    Task<ProxyTest> TestAsync(Guid id, CancellationToken cancellationToken);
}
