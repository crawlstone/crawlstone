namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// A token bucket that starts full with a minute's requests and refills evenly.
/// Its owner serializes the calls.
/// </summary>
public sealed class RequestBucket(int perMinute)
{
    private readonly TimeSpan _refill = TimeSpan.FromMinutes(1) / perMinute;

    // The moment it will be full again instead of a count, so nothing refills it on a timer
    private TimeSpan _fullAt;

    public int PerMinute { get; } = perMinute;

    private TimeSpan Capacity => _refill * PerMinute;

    /// <summary>
    /// Takes one request and returns zero, or returns how long until there is one.
    /// </summary>
    public TimeSpan Take(TimeSpan now)
    {
        var fullAt = (IsFullAt(now) ? now : _fullAt) + _refill;
        var wait = fullAt - now - Capacity;
        if (wait > TimeSpan.Zero) return wait;

        _fullAt = fullAt;
        return TimeSpan.Zero;
    }

    public int RemainingAt(TimeSpan now) =>
        IsFullAt(now)
            ? PerMinute
            : (int)((Capacity - (_fullAt - now)) / _refill);

    public bool IsFullAt(TimeSpan now) => _fullAt <= now;
}
