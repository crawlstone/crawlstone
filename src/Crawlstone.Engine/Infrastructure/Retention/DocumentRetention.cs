using System.Linq.Expressions;
using Marten;
using Marten.Linq;
using Npgsql;

namespace Crawlstone.Engine.Infrastructure.Retention;

/// <summary>
/// Documents that go a while after a moment of theirs; a lifetime of null keeps them. The moment needs an index.
/// </summary>
internal sealed class DocumentRetention<TDocument>(
    IDocumentStore store, TimeProvider time, Expression<Func<TDocument, DateTimeOffset>> moment,
    Func<TimeSpan?> lifetime)
    : IRetention
    where TDocument : notnull
{
    public string Name => typeof(TDocument).Name;

    public async Task<int> DeleteNextAsync(int most, CancellationToken cancellationToken)
    {
        if (lifetime() is not { } kept) return 0;

        await store.Storage.Database.EnsureStorageExistsAsync(typeof(TDocument), cancellationToken);

        await using var session = store.QuerySession();
        await using var command = CommandOf(session, time.GetUtcNow() - kept, most);
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        command.Connection = connection;

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // Marten writes the query, so it reads the moment the way the index on it does
    private NpgsqlCommand CommandOf(IQuerySession session, DateTimeOffset limit, int most)
    {
        var command = session
            .Query<TDocument>()
            .Where(IsUpTo(limit))
            .OrderBy(moment)
            .Take(most)
            .ToCommand(FetchType.FetchMany);

        // Everything from there on is what finds the rows, and the ids are all this needs of them
        var query = command.CommandText[command.CommandText.IndexOf(" from ", StringComparison.Ordinal)..];
        var table = store.Options.FindOrResolveDocumentType(typeof(TDocument)).TableName.QualifiedName;
        command.CommandText = ExpiredRows.Delete(table, $"select d.id{query.TrimEnd(';')}");

        return command;
    }

    private Expression<Func<TDocument, bool>> IsUpTo(DateTimeOffset limit)
    {
        var isUpTo = Expression.LessThanOrEqual(moment.Body, Expression.Constant(limit));

        return Expression.Lambda<Func<TDocument, bool>>(isUpTo, moment.Parameters);
    }
}
