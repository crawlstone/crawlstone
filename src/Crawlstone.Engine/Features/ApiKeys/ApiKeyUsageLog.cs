namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// The use of keys since the last write, in memory, so a request never waits for one.
/// </summary>
public sealed class ApiKeyUsageLog(TimeProvider time)
{
    private readonly Lock _changing = new();

    // At most one entry per key that exists
    private Dictionary<Guid, ApiKeyUsage> _pending = [];

    public void Record(Guid keyId) => Add([new ApiKeyUsage(keyId, time.GetUtcNow(), 1)]);

    /// <summary>
    /// Hands over what is pending.
    /// Whoever can't write it gives it back with <see cref="Add"/>.
    /// </summary>
    public IReadOnlyCollection<ApiKeyUsage> Take()
    {
        lock (_changing)
        {
            var taken = _pending;
            _pending = [];

            return taken.Values;
        }
    }

    public void Add(IReadOnlyCollection<ApiKeyUsage> usages)
    {
        lock (_changing)
        {
            foreach (var usage in usages)
            {
                _pending[usage.Id] = _pending.TryGetValue(usage.Id, out var known)
                    ? known.Plus(usage)
                    : usage;
            }
        }
    }
}
