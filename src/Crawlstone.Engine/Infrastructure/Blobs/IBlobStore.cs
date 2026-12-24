using Marten;

namespace Crawlstone.Engine.Infrastructure.Blobs;

/// <summary>Page bodies, job results, screenshots and documents, each under a secret token until it expires.</summary>
public interface IBlobStore
{
    /// <summary>
    /// Writes the content, from its position to its end, in the session's transaction and returns its token. The blob
    /// exists once the session saves its changes.
    /// </summary>
    Task<string> SaveAsync(
        IDocumentSession session, Stream content, string contentType, DateTimeOffset expiresAt,
        CancellationToken cancellationToken);

    /// <summary>The blob, or null when there is none or it has expired. The caller disposes it.</summary>
    Task<Blob?> OpenAsync(string token, CancellationToken cancellationToken);

    /// <summary>Changes how long the blob lives, in the session's transaction.</summary>
    Task KeepUntilAsync(
        IDocumentSession session, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken);

    /// <summary>Removes the blob in the session's transaction: it is gone once the session saves its changes.</summary>
    Task DeleteAsync(IDocumentSession session, string token, CancellationToken cancellationToken);
}
