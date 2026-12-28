using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.ApiKeys.Usage;
using Crawlstone.Engine.Infrastructure.Errors;
using JasperFx.Events;
using Marten;
using Npgsql;

namespace Crawlstone.Engine.ApiKeys.Projections;

/// <summary>
/// The keys in Postgres.
/// </summary>
public sealed partial class ApiKeyStorage(IDocumentStore store, ILogger<ApiKeyStorage> logger)
{
    /// <summary>
    /// The unique index on the names of keys that are not revoked, compared without case.
    /// </summary>
    public const string NameIndex = "mt_doc_apikey_uidx_name";

    /// <summary>
    /// Finds the key whose current or previous secret this is, revoked and expired ones too.
    /// </summary>
    public async Task<ApiKey?> FindAsync(ApiKeySecret secret, CancellationToken cancellationToken)
    {
        var hash = secret.Hash;
        await using var session = store.QuerySession();

        return await session
            .Query<ApiKey>()
            .FirstOrDefaultAsync(key => key.Hash == hash || key.PreviousHash == hash, cancellationToken);
    }

    /// <summary>
    /// Lists every key with its use, the newest first.
    /// </summary>
    public Task<IReadOnlyList<ApiKeyOverview>> ListAsync(CancellationToken cancellationToken) =>
        OverviewsAsync(keys => keys, cancellationToken);

    /// <summary>
    /// Lists those of these keys that there are, with their use, the newest first.
    /// </summary>
    public Task<IReadOnlyList<ApiKeyOverview>> ListAsync(
        IReadOnlyCollection<Guid> keyIds, CancellationToken cancellationToken)
    {
        var ids = keyIds.ToArray();

        return OverviewsAsync(keys => keys.Where(key => key.Id.IsOneOf(ids)), cancellationToken);
    }

    /// <summary>
    /// Opens a session whose events and audit entries name <paramref name="changedBy"/>.
    /// </summary>
    public IDocumentSession OpenChange(string changedBy)
    {
        var session = store.LightweightSession();
        session.LastModifiedBy = changedBy;

        return session;
    }

    /// <summary>
    /// Loads the key's stream with the key, which nobody else changes until the session ends.
    /// </summary>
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

    /// <summary>
    /// Saves a key with a new secret, and counts it as saved when a failure comes after the save went through.
    /// </summary>
    // Such a key is there with this very secret, which nobody else will ever see
    public async Task SaveAsync(
        IDocumentSession session, Guid id, ApiKeySecret secret, CancellationToken cancellationToken)
    {
        try
        {
            await SaveAsync(session, cancellationToken);
        }
        catch (Exception exception) when (exception is not CrawlstoneException)
        {
            if (!await HasSecretAsync(id, secret)) throw;

            LogSavedAllTheSame(exception, id);
        }
    }

    // Not with the token of the caller, whose leaving may be the failure
    private async Task<bool> HasSecretAsync(Guid id, ApiKeySecret secret)
    {
        try
        {
            await using var session = store.QuerySession();
            var key = await session.LoadAsync<ApiKey>(id, CancellationToken.None);

            return key?.Hash == secret.Hash;
        }
        catch (Exception)
        {
            // The failure of the save says more
            return false;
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

    private async Task<IReadOnlyList<ApiKeyOverview>> OverviewsAsync(
        Func<IQueryable<ApiKey>, IQueryable<ApiKey>> matching, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var keys = await matching(session.Query<ApiKey>())
            .OrderByDescending(key => key.Id)
            .ToListAsync(cancellationToken);

        var ids = keys.Select(key => key.Id);
        var usages = await session.LoadManyAsync<ApiKeyUsage>(cancellationToken, ids);
        var usageOf = usages.ToDictionary(usage => usage.Id);

        return [.. keys.Select(key => OverviewOf(key, usageOf.GetValueOrDefault(key.Id)))];
    }

    private static ApiKeyOverview OverviewOf(ApiKey key, ApiKeyUsage? usage) =>
        new(key, usage?.LastUsedAt, usage?.Requests ?? 0);

    private static CrawlstoneException NotFound() =>
        new(new CrawlstoneError(ErrorCode.NotFound, "There is no such key."));

    // Two members at the same moment: the check before the save saw neither key
    private static bool IsNameTaken(Exception? exception) =>
        exception switch
        {
            null => false,
            PostgresException { ConstraintName: NameIndex } => true,
            _ => IsNameTaken(exception.InnerException)
        };

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The API key {KeyId} was saved, but something failed after that")]
    private partial void LogSavedAllTheSame(Exception exception, Guid keyId);
}
