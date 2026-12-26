namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// The requests of the last 24 hours.
/// </summary>
/// <param name="Hours">One count per hour touched, the newest last; the first and the last hour are partial.</param>
/// <param name="Median">The median duration of the requests, <c>null</c> when there were none.</param>
/// <param name="Failures">The most frequent reasons and hosts of failed requests, the largest first, at most 8.</param>
public sealed record ActivitySummary(
    IReadOnlyList<HourCount> Hours,
    TimeSpan? Median,
    IReadOnlyList<FailureGroup> Failures
)
{
    /// <summary>
    /// The number of requests in all the hours.
    /// </summary>
    public int Total => Hours.Sum(hour => hour.Total);

    /// <summary>
    /// The number of failed requests in all the hours.
    /// </summary>
    public int Failed => Hours.Sum(hour => hour.Failed);
}
