using System.Text.Json.Serialization;
using Crawlstone.Engine.Activity.Summary;

namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// A calendar month, which stands for Firecrawl's billing period.
/// </summary>
/// <param name="Usage">What the key used in the month.</param>
/// <param name="ApiKey">The name of the key, <c>null</c> unless the caller asked for it.</param>
public abstract record CompatPeriod([property: JsonIgnore] MonthlyUsage Usage, string? ApiKey)
{
    /// <summary>
    /// The first second of the month, in UTC.
    /// </summary>
    public DateTimeOffset StartDate => Usage.Month;

    /// <summary>
    /// The last second of the month, in UTC.
    /// </summary>
    public DateTimeOffset EndDate => Usage.Month.AddMonths(1).AddSeconds(-1);
}
