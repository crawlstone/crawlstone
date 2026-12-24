using Crawlstone.Engine.Infrastructure.Blobs;
using Marten;

namespace Crawlstone.Engine.Tests.Features.Scraping.Support;

// A database that takes a question and never answers it
public sealed class HangingBlobs : IBlobStore
{
    private readonly TaskCompletionSource _asked = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Asked => _asked.Task;

    public Task<string> SaveAsync(
        IDocumentSession session, Stream content, string contentType, DateTimeOffset expiresAt,
        CancellationToken cancellationToken) =>
        HangAsync<string>(cancellationToken);

    public Task<Blob?> OpenAsync(string token, CancellationToken cancellationToken) =>
        HangAsync<Blob?>(cancellationToken);

    public Task KeepUntilAsync(
        IDocumentSession session, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken) =>
        HangAsync<string>(cancellationToken);

    public Task DeleteAsync(IDocumentSession session, string token, CancellationToken cancellationToken) =>
        HangAsync<string>(cancellationToken);

    private Task<T> HangAsync<T>(CancellationToken cancellationToken)
    {
        _asked.TrySetResult();
        return new TaskCompletionSource<T>().Task.WaitAsync(cancellationToken);
    }
}
