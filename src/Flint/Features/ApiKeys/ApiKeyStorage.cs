using Flint.Infrastructure.Errors;
using JasperFx.Events;
using Marten;
using Npgsql;

namespace Flint.Features.ApiKeys;

/// <summary>The keys in Postgres.</summary>
public sealed class ApiKeyStorage(IDocumentStore store)
{
    // Names compare without case among the keys that are not revoked
    public const string NameIndex = "mt_doc_apikey_uidx_name";

    public async Task<ApiKey?> FindAsync(ApiKeySecret secret, CancellationToken cancellationToken)
    {
        var hash = secret.Hash;
        await using var session = store.QuerySession();

        return await session
            .Query<ApiKey>()
            .FirstOrDefaultAsync(key => key.Hash == hash || key.PreviousHash == hash, cancellationToken);
    }

    /// <summary>Every key with its use, the newest first.</summary>
    public async Task<IReadOnlyList<ApiKeyOverview>> ListAsync(CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var keys = await session
            .Query<ApiKey>()
            .OrderByDescending(key => key.Id)
            .ToListAsync(cancellationToken);

        var ids = keys.Select(key => key.Id);
        var usages = await session.LoadManyAsync<ApiKeyUsage>(cancellationToken, ids);
        var usageOf = usages.ToDictionary(usage => usage.Id);

        return [.. keys.Select(key => OverviewOf(key, usageOf.GetValueOrDefault(key.Id)))];
    }

    /// <summary>A session whose events and audit entries name `changedBy`.</summary>
    public IDocumentSession OpenChange(string changedBy)
    {
        var session = store.LightweightSession();
        session.LastModifiedBy = changedBy;

        return session;
    }

    /// <summary>The key's stream with the key, which nobody else changes until the session ends.</summary>
    public async Task<IEventStream<ApiKey>> LockAsync(
        IDocumentSession session, Guid id, CancellationToken cancellationToken)
    {
        var stream = await session.Events.FetchForExclusiveWriting<ApiKey>(id, cancellationToken);

        return stream.Aggregate is null
            ? throw NotFound()
            : stream;
    }

    public async Task SaveAsync(IDocumentSession session, CancellationToken cancellationToken)
    {
        try
        {
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (IsNameTaken(exception))
        {
            throw ApiKeyRules.NameTaken();
        }
    }

    public async Task CheckNameIsFreeAsync(
        IQuerySession session, string name, Guid id, CancellationToken cancellationToken)
    {
        var lowerName = name.ToLowerInvariant();
        var isTaken = await session
            .Query<ApiKey>()
            .Where(key => key.Name.ToLower() == lowerName && key.Id != id)
            .AnyAsync(key => !key.RevokedAt.HasValue, cancellationToken);

        if (isTaken) throw ApiKeyRules.NameTaken();
    }

    private static ApiKeyOverview OverviewOf(ApiKey key, ApiKeyUsage? usage) =>
        new(key, usage?.LastUsedAt, usage?.Requests ?? 0);

    private static FlintException NotFound() => new(new FlintError(ErrorCode.NotFound, "There is no such key."));

    // Two members at the same moment: the check before the save saw neither key
    private static bool IsNameTaken(Exception? exception) =>
        exception switch
        {
            null => false,
            PostgresException { ConstraintName: NameIndex } => true,
            _ => IsNameTaken(exception.InnerException)
        };
}
