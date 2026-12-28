using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies.ValueObjects;
using JasperFx.Events;
using Marten;
using Npgsql;

namespace Crawlstone.Engine.Proxies.Storage;

/// <summary>
/// Keeps the proxies in Postgres.
/// </summary>
public sealed class ProxyStorage(IDocumentStore store, ProxyCatalog catalog)
{
    // One change at a time on all instances, so nobody adds what another one just did
    private const string LockChanges = "select pg_advisory_xact_lock(hashtextextended('crawlstone_proxies', 0))";

    public static CrawlstoneException NotFound() =>
        new(new CrawlstoneError(ErrorCode.NotFound, "There is no such proxy."));

    public async Task<ProxyEndpoint?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        return await session.LoadAsync<ProxyEndpoint>(id, cancellationToken);
    }

    /// <summary>
    /// Opens a session whose events name <paramref name="changedBy"/> and which no other change runs beside.
    /// </summary>
    public async Task<IDocumentSession> OpenChangeAsync(string changedBy, CancellationToken cancellationToken)
    {
        var session = store.LightweightSession();

        try
        {
            session.LastModifiedBy = changedBy;
            await session.BeginTransactionAsync(cancellationToken);
            await using var command = new NpgsqlCommand(LockChanges, session.Connection);
            await command.ExecuteNonQueryAsync(cancellationToken);

            return session;
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    public async Task<IEventStream<ProxyEndpoint>> LoadAsync(
        IDocumentSession session, Guid id, CancellationToken cancellationToken)
    {
        var stream = await session.Events.FetchForWriting<ProxyEndpoint>(id, cancellationToken);

        return stream.Aggregate is null
            ? throw NotFound()
            : stream;
    }

    /// <summary>
    /// The <see cref="ProxyEndpoint.Key"/> of every proxy there is.
    /// </summary>
    public async Task<IReadOnlySet<string>> KeysAsync(IQuerySession session, CancellationToken cancellationToken)
    {
        var keys = await session
            .Query<ProxyEndpoint>()
            .Select(proxy => proxy.Key)
            .ToListAsync(cancellationToken);

        return keys.ToHashSet();
    }

    public async Task<IReadOnlySet<string>> KeysAsync(CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        return await KeysAsync(session, cancellationToken);
    }

    public async Task CheckIsNewAsync(
        IQuerySession session, string key, Guid id, CancellationToken cancellationToken)
    {
        var isThere = await session
            .Query<ProxyEndpoint>()
            .AnyAsync(proxy => proxy.Key == key && proxy.Id != id, cancellationToken);

        if (isThere) throw ProxyRules.AlreadyThere();
    }

    public async Task SaveAsync(IDocumentSession session, CancellationToken cancellationToken)
    {
        await session.SaveChangesAsync(cancellationToken);
        catalog.Invalidate();
    }
}
