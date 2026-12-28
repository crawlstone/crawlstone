using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Npgsql;

namespace Crawlstone.Engine.Infrastructure.Blobs;

// Nobody opens a blob past its time, whoever has opened it before reads on from the database's snapshot
internal sealed class BlobRetention(NpgsqlDataSource database, BlobTable table, TimeProvider time) : IRetention
{
    public string Name => "Blob";

    public async Task<int> DeleteNextAsync(int most, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand(table.DeleteExpired);
        command.Parameters.Add(new() { Value = time.GetUtcNow().ToUniversalTime() });
        command.Parameters.Add(new() { Value = most });

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
