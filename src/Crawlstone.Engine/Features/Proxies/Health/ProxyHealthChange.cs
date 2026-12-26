namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>
/// What one instance saw of a proxy since it last wrote.
/// </summary>
/// <param name="Id">The id of the proxy.</param>
public sealed record ProxyHealthChange(Guid Id)
{
    /// <summary>
    /// How many uses succeeded.
    /// </summary>
    public int Successes { get; init; }

    /// <summary>
    /// How many uses failed.
    /// </summary>
    public int Failures { get; init; }

    /// <summary>
    /// How many uses failed after the last success.
    /// </summary>
    public int FailuresInARow { get; init; }

    /// <summary>
    /// Whether the last use failed because the proxy refused its user name or password.
    /// </summary>
    public bool IsWrongPassword { get; init; }

    /// <summary>
    /// Whether one failure is enough for a rest, since no site can have caused it.
    /// </summary>
    public bool IsCertain { get; init; }

    /// <summary>
    /// When a use last succeeded, <c>null</c> when none did.
    /// </summary>
    public DateTimeOffset? LastSuccessAt { get; init; }

    /// <summary>
    /// When a use last failed, <c>null</c> when none did.
    /// </summary>
    public DateTimeOffset? LastFailureAt { get; init; }

    /// <summary>
    /// When the proxy was last used.
    /// </summary>
    public DateTimeOffset? LastUsedAt { get; init; }

    /// <summary>
    /// The message of the last failure, <c>null</c> when there is none since the last success.
    /// </summary>
    public string? LastError { get; init; }

    /// <summary>
    /// The test behind this change, <c>null</c> when no test ran.
    /// </summary>
    public ProxyCheck? Check { get; init; }

    /// <summary>
    /// When the test in <see cref="Check"/> began, <c>null</c> when no test ran.
    /// </summary>
    public DateTimeOffset? TestedSince { get; init; }

    /// <summary>
    /// The uses per hour.
    /// </summary>
    public IReadOnlyList<ProxyHour> Hours { get; init; } = [];

    /// <summary>
    /// A change for one successful use.
    /// </summary>
    /// <param name="id">The id of the proxy.</param>
    /// <param name="at">When it was used.</param>
    public static ProxyHealthChange Success(Guid id, DateTimeOffset at) =>
        new(id)
        {
            Successes = 1,
            LastSuccessAt = at,
            LastUsedAt = at,
            Hours = [new ProxyHour(HourOf(at), 1, 0)]
        };

    /// <summary>
    /// A change for one failed use.
    /// </summary>
    /// <param name="id">The id of the proxy.</param>
    /// <param name="at">When it was used.</param>
    /// <param name="error">The message of the failure.</param>
    /// <param name="isWrongPassword">Whether the proxy refused its user name or password.</param>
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

    /// <summary>
    /// This change and a later one as one.
    /// </summary>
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
