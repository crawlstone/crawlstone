namespace Crawlstone.Engine.Features.Fetching;

// At capacity the entry that ends first leaves
internal sealed class ExpiringCache<T>(int capacity, TimeProvider time) where T : class
{
    private readonly Lock _lock = new();

    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    public T? Find(string key)
    {
        lock (_lock)
        {
            return _entries.TryGetValue(key, out var entry) && entry.ExpiresAt > time.GetUtcNow()
                ? entry.Value
                : null;
        }
    }

    public void Store(string key, T value, DateTimeOffset expiresAt)
    {
        lock (_lock)
        {
            _entries.Remove(key);
            if (_entries.Count >= capacity) RemoveFirstToExpire();

            _entries[key] = new Entry(value, expiresAt);
        }
    }

    private void RemoveFirstToExpire()
    {
        var first = _entries.MinBy(entry => entry.Value.ExpiresAt);
        _entries.Remove(first.Key);
    }

    private sealed record Entry(T Value, DateTimeOffset ExpiresAt);
}
