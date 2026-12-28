using System.Buffers.Text;
using System.Data;
using System.IO.Compression;
using System.Security.Cryptography;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Marten;
using Npgsql;
using NpgsqlTypes;

namespace Crawlstone.Engine.Infrastructure.Blobs;

/// <summary>
/// Keeps blobs as <c>bytea</c> rows of <c>crawlstone_blobs</c>, streamed both ways, textual content as brotli.
/// </summary>
public sealed class BlobStore(NpgsqlDataSource database, Ids ids, TimeProvider time, BlobTable table) : IBlobStore
{
    private const int TokenBytes = 32;

    private const string Brotli = "br";

    private const int BufferBytes = 81920;

    // Marten commits only a session with work of its own; a row would be read as another operation's answer
    private const string CommitMarker = "do $$ begin end $$";

    public async Task<string> SaveAsync(
        IDocumentSession session, Stream content, string contentType, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        var encoding = IsTextual(contentType)
            ? Brotli
            : null;

        // Spooled to disk, so memory holds one buffer however large the content is
        await using var spool = CreateSpool();
        var size = await SpoolAsync(content, spool, encoding, cancellationToken);
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));

        await session.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(table.Insert, session.Connection);
        command.Parameters.Add(new() { Value = ids.New() });
        command.Parameters.Add(new() { Value = token });
        command.Parameters.Add(new() { Value = spool, NpgsqlDbType = NpgsqlDbType.Bytea });
        command.Parameters.Add(new() { Value = contentType });
        command.Parameters.Add(new() { Value = (object?)encoding ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text });
        command.Parameters.Add(new() { Value = size });
        command.Parameters.Add(new() { Value = time.GetUtcNow().ToUniversalTime() });
        command.Parameters.Add(new() { Value = expiresAt.ToUniversalTime() });
        await command.ExecuteNonQueryAsync(cancellationToken);
        session.QueueSqlCommand(CommitMarker);

        return token;
    }

    public async Task<Blob?> OpenAsync(string token, CancellationToken cancellationToken)
    {
        var command = database.CreateCommand(table.Select);
        command.Parameters.Add(new() { Value = token });
        command.Parameters.Add(new() { Value = time.GetUtcNow().ToUniversalTime() });

        try
        {
            // Sequential access reads the content as it goes instead of buffering the row
            var behavior = CommandBehavior.SequentialAccess | CommandBehavior.SingleRow;
            var reader = await command.ExecuteReaderAsync(behavior, cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
                return await ReadBlobAsync(reader, command, cancellationToken);

            await reader.DisposeAsync();
            await command.DisposeAsync();

            return null;
        }
        catch
        {
            // Disposing the command returns its connection, which a cancelled open would otherwise keep
            await command.DisposeAsync();
            throw;
        }
    }

    public async Task KeepUntilAsync(
        IDocumentSession session, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        await session.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(table.Keep, session.Connection);
        command.Parameters.Add(new() { Value = token });
        command.Parameters.Add(new() { Value = expiresAt.ToUniversalTime() });
        await command.ExecuteNonQueryAsync(cancellationToken);
        session.QueueSqlCommand(CommitMarker);
    }

    public async Task DeleteAsync(IDocumentSession session, string token, CancellationToken cancellationToken)
    {
        await session.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(table.Delete, session.Connection);
        command.Parameters.Add(new() { Value = token });
        await command.ExecuteNonQueryAsync(cancellationToken);
        session.QueueSqlCommand(CommitMarker);
    }

    // The columns in the order of BlobTable.Select, since sequential access reads each once
    private static async Task<Blob> ReadBlobAsync(
        NpgsqlDataReader reader, NpgsqlCommand command, CancellationToken cancellationToken)
    {
        var contentType = reader.GetString(0);
        var encoding = await reader.IsDBNullAsync(1, cancellationToken)
            ? null
            : reader.GetString(1);

        var size = reader.GetInt64(2);
        var stored = reader.GetStream(3);
        var content = encoding is Brotli
            ? new BrotliStream(stored, CompressionMode.Decompress)
            : stored;

        return new(content, contentType, size, reader, command);
    }

    private static bool IsTextual(string contentType)
    {
        var type = contentType.Split(';')[0].Trim().ToLowerInvariant();

        return type.StartsWith("text/", StringComparison.Ordinal)
            || type is "application/json" or "application/xml" or "application/javascript"
            || type.EndsWith("+json", StringComparison.Ordinal)
            || type.EndsWith("+xml", StringComparison.Ordinal);
    }

    private static FileStream CreateSpool()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        return new(
            path: path,
            mode: FileMode.CreateNew,
            access: FileAccess.ReadWrite,
            share: FileShare.None,
            bufferSize: BufferBytes,
            options: FileOptions.Asynchronous | FileOptions.DeleteOnClose);
    }

    // Returns the size before compression and leaves the spool at its start
    private static async Task<long> SpoolAsync(
        Stream content, FileStream spool, string? encoding, CancellationToken cancellationToken)
    {
        long size;

        if (encoding is Brotli)
        {
            await using var compressed = new BrotliStream(spool, CompressionLevel.Optimal, leaveOpen: true);
            size = await CopyAsync(content, compressed, cancellationToken);
        }
        else
        {
            size = await CopyAsync(content, spool, cancellationToken);
        }

        spool.Position = 0;

        return size;
    }

    private static async Task<long> CopyAsync(Stream source, Stream target, CancellationToken cancellationToken)
    {
        var buffer = new byte[BufferBytes];
        var size = 0L;

        while (await source.ReadAsync(buffer, cancellationToken) is var read && read > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            size += read;
        }

        return size;
    }
}
