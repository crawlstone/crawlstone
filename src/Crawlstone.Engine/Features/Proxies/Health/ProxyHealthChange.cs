namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>What one instance saw of a proxy since it last wrote.</summary>
public sealed record ProxyHealthChange(Guid Id)
{
    public int Successes { get; init; }

    public int Failures { get; init; }

    /// <summary>Failures after the last success.</summary>
    public int FailuresInARow { get; init; }

    // Whether the last of them was a refused password
    public bool IsWrongPassword { get; init; }

    /// <summary>Whether one of them is enough for a rest, since no site can have brought it about.</summary>
    public bool IsCertain { get; init; }

    public DateTimeOffset? LastSuccessAt { get; init; }

    public DateTimeOffset? LastFailureAt { get; init; }

    public DateTimeOffset? LastUsedAt { get; init; }

    public string? LastError { get; init; }

    public ProxyCheck? Check { get; init; }

    /// <summary>When the test of `Check` began.</summary>
    public DateTimeOffset? TestedSince { get; init; }

    public IReadOnlyList<ProxyHour> Hours { get; init; } = [];

    public static ProxyHealthChange Success(Guid id, DateTimeOffset at) =>
        new(id)
        {
            Successes = 1,
            LastSuccessAt = at,
            LastUsedAt = at,
            Hours = [new ProxyHour(HourOf(at), 1, 0)]
        };

    public static ProxyHealthChange Failure(Guid id, DateTimeOffset at, string error, bool isWrongPassword) =>
        new(id)
        {
            Failures = 1,
            FailuresInARow = 1,
            LastUsedAt = at,
            LastFailureAt = at,
            LastError = error,
            IsCertain = isWrongPassword,
            IsWrongPassword = isWrongPassword,
            Hours = [new ProxyHour(HourOf(at), 0, 1)]
        };

    public ProxyHealthChange Then(ProxyHealthChange next) =>
        next with
        {
            Successes = Successes + next.Successes,
            Failures = Failures + next.Failures,
            FailuresInARow = next.LastSuccessAt is null ? FailuresInARow + next.FailuresInARow : next.FailuresInARow,
            IsCertain = next.IsCertain || (next.LastSuccessAt is null && IsCertain),
            LastSuccessAt = next.LastSuccessAt ?? LastSuccessAt,
            LastFailureAt = next.LastFailureAt ?? LastFailureAt,
            LastUsedAt = next.LastUsedAt ?? LastUsedAt,
            LastError = next.LastSuccessAt is null ? next.LastError ?? LastError : next.LastError,
            Check = next.Check ?? Check,
            TestedSince = next.TestedSince ?? TestedSince,
            Hours = [.. ProxyHealth.Merge(Hours, next.Hours)]
        };

    private static DateTimeOffset HourOf(DateTimeOffset time) =>
        new(time.Year, time.Month, time.Day, time.Hour, 0, 0, time.Offset);
}
