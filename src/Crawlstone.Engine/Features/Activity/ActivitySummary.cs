namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// What happened in the last 24 hours: every hour they touch, the newest last. The first and the last are parts.
/// </summary>
public sealed record ActivitySummary(
    IReadOnlyList<HourCount> Hours,
    TimeSpan? Median,
    IReadOnlyList<FailureGroup> Failures
)
{
    public int Total => Hours.Sum(hour => hour.Total);

    public int Failed => Hours.Sum(hour => hour.Failed);
}
