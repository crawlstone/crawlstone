using Crawlstone.Engine.Infrastructure.Blobs;
using Marten;

namespace Crawlstone.Engine.Tests.Infrastructure.Blobs.Support;

// Tells whether the last blob it opened was given back
public sealed class WatchedBlobStore(IBlobStore blobs) : IBlobStore, IAsyncDisposable
{
    public bool IsClosed { get; private set; }

    public async Task<Blob?> OpenAsync(string token, CancellationToken cancellationToken)
    {
        var blob = await blobs.OpenAsync(token, cancellationToken);

        return blob is null
            ? null
            : new Blob(blob.Content, blob.ContentType, blob.Size, blob, this);
    }

    public ValueTask DisposeAsync()
    {
        IsClosed = true;
        return ValueTask.CompletedTask;
    }

    public Task<string> SaveAsync(
        IDocumentSession session, Stream content, string contentType, DateTimeOffset expiresAt,
        CancellationToken cancellationToken) =>
        blobs.SaveAsync(session, content, contentType, expiresAt, cancellationToken);

    public Task KeepUntilAsync(
        IDocumentSession session, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken) =>
        blobs.KeepUntilAsync(session, token, expiresAt, cancellationToken);

    public Task DeleteAsync(IDocumentSession session, string token, CancellationToken cancellationToken) =>
        blobs.DeleteAsync(session, token, cancellationToken);
}
