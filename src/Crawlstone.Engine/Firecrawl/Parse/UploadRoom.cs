using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Firecrawl.Parse;

// How much of the disk uploads may take, those that still arrive or wait for a slot included
internal sealed class UploadRoom
{
    public const long MaxBytes = 2 * MaxBytesOfKey;

    // So one key can't keep all others out
    public const long MaxBytesOfKey = 1024 * 1024 * 1024;

    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);

    private readonly Lock _changing = new();

    // Only keys that have a file here. A person has none and counts as one
    private readonly Dictionary<Guid, long> _taken = [];

    /// <summary>
    /// Takes the room until the result is disposed.
    /// </summary>
    /// <exception cref="CrawlstoneException">Too little is left, <c>rate_limited</c>.</exception>
    public IDisposable Take(Caller caller, long bytes)
    {
        var key = caller.KeyId ?? Guid.Empty;

        lock (_changing)
        {
            var ofKey = _taken.GetValueOrDefault(key) + bytes;
            if (ofKey > MaxBytesOfKey || _taken.Values.Sum() + bytes > MaxBytes) throw Full();

            _taken[key] = ofKey;
        }

        return new Place(this, key, bytes);
    }

    private void Release(Guid key, long bytes)
    {
        lock (_changing)
        {
            _taken[key] -= bytes;
            if (_taken[key] == 0) _taken.Remove(key);
        }
    }

    private static CrawlstoneException Full() =>
        new(new CrawlstoneError(ErrorCode.RateLimited, "Too many files are being read already. Try again in a moment.")
        {
            RetryAfter = RetryAfter
        });

    private sealed class Place(UploadRoom room, Guid key, long bytes) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) room.Release(key, bytes);
        }
    }
}
