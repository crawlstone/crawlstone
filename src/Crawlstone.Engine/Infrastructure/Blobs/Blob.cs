namespace Crawlstone.Engine.Infrastructure.Blobs;

/// <summary>
/// A stored file being read: its content streams from the database until the blob is disposed.
/// </summary>
public sealed class Blob(Stream content, string contentType, long size, params IAsyncDisposable[] owned)
    : IAsyncDisposable
{
    public Stream Content { get; } = content;

    public string ContentType { get; } = contentType;

    /// <summary>
    /// The size in bytes of the content as it was saved, before any compression.
    /// </summary>
    public long Size { get; } = size;

    public async ValueTask DisposeAsync()
    {
        await Content.DisposeAsync();

        foreach (var resource in owned)
        {
            await resource.DisposeAsync();
        }
    }
}
