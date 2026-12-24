namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>How a proxy does, counted by all instances together.</summary>
public sealed record ProxyHealth(Guid Id)
{
    public const string WrongPassword = "Rejected the credentials";

    private static readonly TimeSpan LongestRest = TimeSpan.FromHours(2);

    // Only its owner can mend it
    private static readonly TimeSpan RestOfWrongPassword = TimeSpan.FromHours(1);

    private static readonly TimeSpan Memory = TimeSpan.FromHours(24);

    public long Successes { get; init; }

    public long Failures { get; init; }

    public int FailuresInARow { get; init; }

    /// <summary>Rests since the proxy last worked.</summary>
    public int Rests { get; init; }

    public DateTimeOffset? RestingSince { get; init; }

    /// <summary>Set while the proxy rests, and after that until a test has shown that it works.</summary>
    public DateTimeOffset? RestUntil { get; init; }

    /// <summary>When its last test began that only a suspicion asked for.</summary>
    public DateTimeOffset? SuspectedAt { get; init; }

    /// <summary>When it became new or different, until a test that began later has ended.</summary>
    public DateTimeOffset? TestOwedSince { get; init; }

    /// <summary>When whichever instance looks then takes the test it is owed, as nobody has run it by now.</summary>
    public DateTimeOffset? TestDueAt { get; init; }

    public DateTimeOffset? LastUsedAt { get; init; }

    public DateTimeOffset? LastFailureAt { get; init; }

    public string? LastError { get; init; }

    public ProxyCheck? LastCheck { get; init; }

    /// <summary>The last day, the newest hour last.</summary>
    public IReadOnlyList<ProxyHour> Hours { get; init; } = [];

    public bool IsResting => RestUntil is not null;

    /// <summary>With what happened since, wherever it did, and the rest it earns.</summary>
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

    /// <summary>Owes the proxy no test any more, unless it changed after this one began.</summary>
    public ProxyHealth TestedFrom(DateTimeOffset start) =>
        start < TestOwedSince
            ? this
            : this with
            {
                TestOwedSince = null,
                TestDueAt = null
            };

    public ProxyHealth Recovered() =>
        this with
        {
            Rests = 0,
            FailuresInARow = 0,
            LastError = null,
            RestUntil = null,
            RestingSince = null
        };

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
