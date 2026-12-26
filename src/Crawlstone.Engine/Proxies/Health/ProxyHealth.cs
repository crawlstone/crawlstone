using Crawlstone.Engine.Proxies.Options;

namespace Crawlstone.Engine.Proxies.Health;

/// <summary>
/// How a proxy does, counted by all instances together.
/// </summary>
/// <param name="Id">The id of the proxy.</param>
public sealed record ProxyHealth(Guid Id)
{
    /// <summary>
    /// The message of a proxy that refused its user name or password.
    /// </summary>
    public const string WrongPassword = "Rejected the credentials";

    private static readonly TimeSpan LongestRest = TimeSpan.FromHours(2);

    // Only its owner can mend it
    private static readonly TimeSpan RestOfWrongPassword = TimeSpan.FromHours(1);

    private static readonly TimeSpan Memory = TimeSpan.FromHours(24);

    /// <summary>
    /// How many uses of the proxy succeeded.
    /// </summary>
    public long Successes { get; init; }

    /// <summary>
    /// How many uses of the proxy failed.
    /// </summary>
    public long Failures { get; init; }

    /// <summary>
    /// How many uses failed since the last one that succeeded.
    /// </summary>
    public int FailuresInARow { get; init; }

    /// <summary>
    /// How many rests the proxy had since it last worked.
    /// </summary>
    public int Rests { get; init; }

    /// <summary>
    /// When the latest rest began, <c>null</c> when it never rested since it last worked.
    /// </summary>
    public DateTimeOffset? RestingSince { get; init; }

    /// <summary>
    /// When the rest ends, <c>null</c> for a proxy that does not rest.
    /// A time in the past means that the rest is over but nothing has ended it yet.
    /// </summary>
    public DateTimeOffset? RestUntil { get; init; }

    /// <summary>
    /// When the last test began that only a suspicion asked for, <c>null</c> when there was none.
    /// </summary>
    public DateTimeOffset? SuspectedAt { get; init; }

    /// <summary>
    /// Since when a test of the new, changed or switched on proxy is owed, <c>null</c> when none is.
    /// </summary>
    public DateTimeOffset? TestOwedSince { get; init; }

    /// <summary>
    /// When any instance may take over the owed test, <c>null</c> when none is owed.
    /// </summary>
    public DateTimeOffset? TestDueAt { get; init; }

    /// <summary>
    /// When the proxy was last used, <c>null</c> when never.
    /// </summary>
    public DateTimeOffset? LastUsedAt { get; init; }

    /// <summary>
    /// When a use of the proxy last failed, <c>null</c> when none did.
    /// </summary>
    public DateTimeOffset? LastFailureAt { get; init; }

    /// <summary>
    /// The message of the last failure, <c>null</c> when none happened since the proxy last worked.
    /// </summary>
    public string? LastError { get; init; }

    /// <summary>
    /// The last test, <c>null</c> when the proxy was never tested.
    /// </summary>
    public ProxyCheck? LastCheck { get; init; }

    /// <summary>
    /// The uses of the last day per hour, the newest hour last.
    /// </summary>
    public IReadOnlyList<ProxyHour> Hours { get; init; } = [];

    /// <summary>
    /// Whether the proxy rests or still waits for the test that ends its rest.
    /// </summary>
    public bool IsResting => RestUntil is not null;

    /// <summary>
    /// The health with a change added, and with the rest that it earns.
    /// </summary>
    public ProxyHealth Plus(ProxyHealthChange change, ProxiesOptions options, DateTimeOffset now)
    {
        var known = HasWorkedSince(change) ? Recovered() : this;
        var counted = known with
        {
            Successes = Successes + change.Successes,
            Failures = Failures + change.Failures,
            FailuresInARow = known.FailuresInARow + change.FailuresInARow,
            LastUsedAt = Later(LastUsedAt, change.LastUsedAt),
            LastFailureAt = Later(LastFailureAt, change.LastFailureAt),
            LastError = change.LastError ?? known.LastError,
            LastCheck = change.Check ?? LastCheck,
            Hours = [.. Merge(Hours, change.Hours).Where(hour => hour.Start > now - Memory)]
        };

        var tested = change is { Check: not null, TestedSince: { } start }
            ? counted.TestedFrom(start)
            : counted;

        return tested.RestAfter(change, options) is { } rest
            ? tested.Rest(rest, now)
            : tested;
    }

    /// <summary>
    /// The health after a test that began at <paramref name="start"/>.
    /// An owed test stays owed when the proxy changed after that time.
    /// </summary>
    public ProxyHealth TestedFrom(DateTimeOffset start) =>
        start < TestOwedSince
            ? this
            : this with
            {
                TestOwedSince = null,
                TestDueAt = null
            };

    /// <summary>
    /// The health of a proxy that works again: no rests, no failures in a row and no error.
    /// </summary>
    public ProxyHealth Recovered() =>
        this with
        {
            Rests = 0,
            FailuresInARow = 0,
            LastError = null,
            RestUntil = null,
            RestingSince = null
        };

    /// <summary>
    /// Adds up two lists of hours, the oldest hour first.
    /// </summary>
    public static IEnumerable<ProxyHour> Merge(IEnumerable<ProxyHour> hours, IEnumerable<ProxyHour> more) =>
        hours
            .Concat(more)
            .GroupBy(hour => hour.Start)
            .OrderBy(hour => hour.Key)
            .Select(hour => new ProxyHour(hour.Key, hour.Sum(x => x.Successes), hour.Sum(x => x.Failures)));

    // What another instance reports late says nothing about a proxy that failed since
    private bool HasWorkedSince(ProxyHealthChange change)
    {
        if (change.LastSuccessAt is not { } at || at < LastFailureAt) return false;

        // The test of a rest can end in the moment that began it
        return change.Check is { Passed: true } || RestingSince is null || at > RestingSince;
    }

    private TimeSpan? RestAfter(ProxyHealthChange change, ProxiesOptions options)
    {
        if (change.FailuresInARow == 0) return null;
        if (!IsDue(change, options)) return null;
        if (change.IsWrongPassword) return RestOfWrongPassword;

        var rest = TimeSpan.FromMinutes(options.RestMinutes) * Math.Pow(2, Math.Min(Rests, 10));

        return rest < LongestRest
            ? rest
            : LongestRest;
    }

    private bool IsDue(ProxyHealthChange change, ProxiesOptions options)
    {
        // What was on its way when the rest began doesn't make it longer, a test of the resting proxy does
        if (IsResting) return change is { IsCertain: true, TestedSince: { } start } && !(start < RestingSince);

        return change.IsCertain || FailuresInARow >= options.FailuresToRest;
    }

    private ProxyHealth Rest(TimeSpan rest, DateTimeOffset now) =>
        this with
        {
            Rests = Rests + 1,
            RestingSince = now,
            RestUntil = now + rest
        };

    private static DateTimeOffset? Later(DateTimeOffset? one, DateTimeOffset? other) =>
        one > other || other is null
            ? one
            : other;
}
