using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Features.Proxies.Health;
using Crawlstone.Engine.Features.Proxies.Importing;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Persistence;
using Marten;

namespace Crawlstone.Engine.Features.Proxies;

/// <summary>
/// The one way to change proxies. A refusal is a `CrawlstoneException`. No Wolverine commands: they carry a password,
/// which a queue would store in clear.
/// </summary>
public sealed class ProxyAdministration(
    ProxyStorage storage, ProxyCatalog catalog, ProxySecrets secrets, ProxyChecks checks,
    ProxyHealthStorage health, Ids ids, ILogger<ProxyAdministration> logger) : IProxyAdministration
{
    /// <summary>Every proxy with its health, the oldest first.</summary>
    public Task<IReadOnlyList<ProxyState>> ListAsync(CancellationToken cancellationToken) =>
        catalog.ListAsync(cancellationToken);

    /// <summary>Adds a proxy, which is used from now on and tested soon.</summary>
    public async Task<Guid> AddAsync(ProxyDetails proxy, Caller by, CancellationToken cancellationToken)
    {
        var details = ProxyRules.Normalize(proxy);
        ProxyRules.Check(details);

        await using var session = await storage.OpenChangeAsync(by.Name, cancellationToken);
        var id = ids.New();
        await storage.CheckIsNewAsync(session, details.Key, id, cancellationToken);

        session.Events.StartStream<ProxyEndpoint>(id, AddedFrom(details));
        await health.OweTestsAsync(session, [id], cancellationToken);
        await storage.SaveAsync(session, cancellationToken);
        logger.LogInformation("Added the proxy {ProxyId}", id);
        checks.Enqueue(id);

        return id;
    }

    /// <summary>What an import of the list would do; adds nothing.</summary>
    public async Task<ProxyImport> PreviewAsync(ProxyList list, CancellationToken cancellationToken) =>
        ProxyImport.Of(list, await storage.KeysAsync(cancellationToken));

    /// <summary>Adds every proxy of the list that is right and new, all of them or, when that fails, none.</summary>
    public async Task<ProxyImport> ImportAsync(ProxyList list, Caller by, CancellationToken cancellationToken)
    {
        await using var session = await storage.OpenChangeAsync(by.Name, cancellationToken);
        var keys = await storage.KeysAsync(session, cancellationToken);
        var import = ProxyImport.Of(list, keys);
        if (import.New.Count == 0) return import;

        var added = import.New.ToDictionary(_ => ids.New(), line => AddedFrom(line.Proxy));
        foreach (var (id, proxy) in added)
        {
            session.Events.StartStream<ProxyEndpoint>(id, proxy);
        }

        await health.OweTestsAsync(session, added.Keys, cancellationToken);
        await storage.SaveAsync(session, cancellationToken);
        logger.LogInformation("Imported {Count} proxies", added.Count);
        checks.EnqueueImported(added.Keys);

        return import;
    }

    /// <summary>
    /// Changes the fields of a proxy. Without a password it keeps its own, but only for the same address and user:
    /// nobody learns a password by sending it to a proxy of their own. When it isn't as `seen` any more, somebody else
    /// changed it: nothing is saved, and the answer is the proxy as it is now, else null.
    /// </summary>
    public async Task<ProxyEndpoint?> ChangeAsync(
        ProxyEndpoint seen, ProxyDetails proxy, Caller by, CancellationToken cancellationToken)
    {
        var id = seen.Id;
        var details = ProxyRules.Normalize(proxy);
        ProxyRules.Check(details);

        await using var session = await storage.OpenChangeAsync(by.Name, cancellationToken);
        var stream = await storage.LoadAsync(session, id, cancellationToken);
        var known = stream.Aggregate!;
        if (!known.HasFieldsOf(seen)) return known;

        var changed = ChangedFrom(details, PasswordFor(details, known));
        if (changed == ChangedFrom(DetailsOf(known), known.PasswordProtected)) return null;

        await storage.CheckIsNewAsync(session, details.Key, id, cancellationToken);
        stream.AppendOne(changed);
        await health.OweTestsAsync(session, [id], cancellationToken);
        await storage.SaveAsync(session, cancellationToken);
        checks.Enqueue(id);

        return null;
    }

    public async Task EnableAsync(Guid id, Caller by, CancellationToken cancellationToken)
    {
        await SwitchAsync(id, isEnabled: true, by, cancellationToken);
        checks.Enqueue(id);
    }

    /// <summary>Keeps the proxy, but no page goes through it from now on.</summary>
    public Task DisableAsync(Guid id, Caller by, CancellationToken cancellationToken) =>
        SwitchAsync(id, isEnabled: false, by, cancellationToken);

    /// <summary>Removes the proxy with its health for good.</summary>
    public async Task RemoveAsync(Guid id, Caller by, CancellationToken cancellationToken)
    {
        await using var session = await storage.OpenChangeAsync(by.Name, cancellationToken);
        var stream = await storage.LoadAsync(session, id, cancellationToken);
        stream.AppendOne(new ProxyRemoved());

        await health.DeleteAsync(session, id, cancellationToken);
        await storage.SaveAsync(session, cancellationToken);
        logger.LogInformation("Removed the proxy {ProxyId}", id);
    }

    /// <summary>Tests the proxy now; its outcome counts like that of any other use.</summary>
    public Task<ProxyTest> TestAsync(Guid id, CancellationToken cancellationToken) =>
        checks.RunAsync(id, cancellationToken);

    private async Task SwitchAsync(Guid id, bool isEnabled, Caller by, CancellationToken cancellationToken)
    {
        await using var session = await storage.OpenChangeAsync(by.Name, cancellationToken);
        var stream = await storage.LoadAsync(session, id, cancellationToken);
        if (stream.Aggregate!.Enabled == isEnabled) return;

        stream.AppendOne(isEnabled ? new ProxyEnabled() : new ProxyDisabled());
        if (isEnabled) await health.OweTestsAsync(session, [id], cancellationToken);
        await storage.SaveAsync(session, cancellationToken);
    }

    private string? PasswordFor(ProxyDetails details, ProxyEndpoint known)
    {
        if (details.Password is not null) return ProtectedPassword(details.Password, known);
        if (known.PasswordProtected is null || details.User is null) return null;

        return details.Key == known.Key && details.Scheme == known.Scheme
            ? known.PasswordProtected
            : throw ProxyRules.PasswordMissing();
    }

    // The same password encrypts to another text each time, which would look like a change
    private string? ProtectedPassword(string password, ProxyEndpoint known) =>
        password == secrets.Unprotect(known.PasswordProtected)
            ? known.PasswordProtected
            : secrets.Protect(password);

    private ProxyAdded AddedFrom(ProxyDetails details) =>
        new(
            Label: details.Label,
            Scheme: details.Scheme,
            Host: details.Host,
            Port: details.Port,
            User: details.User,
            PasswordProtected: secrets.Protect(details.Password),
            Country: details.Country,
            Note: details.Note);

    private static ProxyChanged ChangedFrom(ProxyDetails details, string? password) =>
        new(
            Label: details.Label,
            Scheme: details.Scheme,
            Host: details.Host,
            Port: details.Port,
            User: details.User,
            PasswordProtected: password,
            Country: details.Country,
            Note: details.Note);

    private static ProxyDetails DetailsOf(ProxyEndpoint proxy) =>
        new(proxy.Scheme, proxy.Host, proxy.Port)
        {
            User = proxy.User,
            Label = proxy.Label,
            Country = proxy.Country,
            Note = proxy.Note
        };
}
