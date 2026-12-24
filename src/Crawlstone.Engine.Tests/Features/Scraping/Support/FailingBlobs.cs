using Crawlstone.Engine.Infrastructure.Blobs;
using Marten;

namespace Crawlstone.Engine.Tests.Features.Scraping.Support;

// A database that is gone
public sealed class FailingBlobs : IBlobStore
{
    public Task<string> SaveAsync(
        IDocumentSession session, Stream content, string contentType, DateTimeOffset expiresAt,
        CancellationToken cancellationToken) =>
        throw new IOException("The connection is closed");

    public Task<Blob?> OpenAsync(string token, CancellationToken cancellationToken) =>
        throw new IOException("The connection is closed");

    public Task KeepUntilAsync(
        IDocumentSession session, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken) =>
        throw new IOException("The connection is closed");

    public Task DeleteAsync(IDocumentSession session, string token, CancellationToken cancellationToken) =>
        throw new IOException("The connection is closed");
}
