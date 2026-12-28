using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Storage;
using Crawlstone.Engine.Proxies.ValueObjects;
using Marten;

namespace Crawlstone.Engine.Proxies;

/// <summary>
/// All proxies with their health, cached until they change here or <see cref="MaxAge"/> passes.
/// </summary>
public sealed class ProxyCatalog(IDocumentStore store, TimeProvider time, ILiveFeed feed) : IDisposable
{
    /// <summary>
    /// How old the cached list may be, so that changes of other instances arrive.
    /// </summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(2);

    private readonly SemaphoreSlim _loading = new(1, 1);

    private Snapshot? _current;

    private int _version;

    public async Task<IReadOnlyList<ProxyState>> ListAsync(CancellationToken cancellationToken)
    {
        if (Fresh() is { } known) return known;

        await _loading.WaitAsync(cancellationToken);

        try
        {
            return Fresh() ?? await LoadAsync(cancellationToken);
        }
        finally
        {
            _loading.Release();
        }
    }

    /// <summary>
    /// Makes the next reader load again, and tells the open pages.
    /// </summary>
    public void Invalidate()
    {
        Interlocked.Increment(ref _version);
        Volatile.Write(ref _current, null);
        feed.Publish(new LiveUpdate(ProxyTopics.Proxies));
    }

    private IReadOnlyList<ProxyState>? Fresh() =>
        Volatile.Read(ref _current) is { } current && time.GetUtcNow() - current.LoadedAt < MaxAge
            ? current.Proxies
            : null;

    private async Task<IReadOnlyList<ProxyState>> LoadAsync(CancellationToken cancellationToken)
    {
        var version = Volatile.Read(ref _version);
        var loadedAt = time.GetUtcNow();

        await using var session = store.QuerySession();
        var proxies = await session
            .Query<ProxyEndpoint>()
            .OrderBy(proxy => proxy.Id)
            .ToListAsync(cancellationToken);

        var health = await session.Query<ProxyHealth>().ToListAsync(cancellationToken);
        var healthOf = health.ToDictionary(known => known.Id);
        IReadOnlyList<ProxyState> states =
            [.. proxies.Select(proxy => new ProxyState(proxy, healthOf.GetValueOrDefault(proxy.Id)))];

        // What changed while this was read may be missing in it
        if (version == Volatile.Read(ref _version)) Volatile.Write(ref _current, new Snapshot(states, loadedAt));

        return states;
    }

    public void Dispose() => _loading.Dispose();

    private sealed record Snapshot(IReadOnlyList<ProxyState> Proxies, DateTimeOffset LoadedAt);
}
