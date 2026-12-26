using Marten;

namespace Crawlstone.Engine.Infrastructure.Blobs;

/// <summary>
/// Stores page bodies, job results, screenshots and documents, each under a secret token until it expires.
/// </summary>
public interface IBlobStore
{
    /// <summary>
    /// Writes the content, from its position to its end, in the session's transaction.
    /// The blob exists once the session saves its changes.
    /// </summary>
    /// <param name="session">The session whose transaction holds the write.</param>
    /// <param name="content">The content to store.</param>
    /// <param name="contentType">The media type of the content.</param>
    /// <param name="expiresAt">When the blob expires.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The secret token of the blob.</returns>
    Task<string> SaveAsync(
        IDocumentSession session, Stream content, string contentType, DateTimeOffset expiresAt,
        CancellationToken cancellationToken);

    /// <summary>
    /// Opens a blob for reading.
    /// The caller disposes it.
    /// </summary>
    /// <param name="token">The token of the blob.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The blob, or <c>null</c> when there is none or it has expired.</returns>
    Task<Blob?> OpenAsync(string token, CancellationToken cancellationToken);

    /// <summary>
    /// Changes when the blob expires, in the session's transaction.
    /// </summary>
    Task KeepUntilAsync(
        IDocumentSession session, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken);

    /// <summary>
    /// Removes the blob in the session's transaction: it is gone once the session saves its changes.
    /// </summary>
    Task DeleteAsync(IDocumentSession session, string token, CancellationToken cancellationToken);
}
