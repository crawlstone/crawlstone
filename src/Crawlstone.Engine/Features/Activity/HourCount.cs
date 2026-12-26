namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// The requests that began in one hour, by how they ended.
/// </summary>
/// <param name="Start">The beginning of the hour, in UTC.</param>
/// <param name="Succeeded">How many of them succeeded.</param>
/// <param name="Failed">How many of them failed.</param>
/// <param name="Cancelled">How many of them were cancelled.</param>
public sealed record HourCount(DateTimeOffset Start, int Succeeded, int Failed, int Cancelled)
{
    /// <summary>
    /// The number of requests in this hour.
    /// </summary>
    public int Total => Succeeded + Failed + Cancelled;
}
