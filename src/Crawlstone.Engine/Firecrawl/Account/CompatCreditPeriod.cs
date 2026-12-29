using Crawlstone.Engine.Activity.Summary;

namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// The credits of a month: one for each scrape, search, map and page of a job that succeeded.
/// </summary>
/// <param name="Usage">What the key used in the month.</param>
/// <param name="ApiKey">The name of the key, <c>null</c> unless the caller asked for it.</param>
public sealed record CompatCreditPeriod(MonthlyUsage Usage, string? ApiKey) : CompatPeriod(Usage, ApiKey)
{
    /// <summary>
    /// The credits, under the name Firecrawl documents.
    /// </summary>
    public long TotalCredits => Usage.Requests;

    /// <summary>
    /// The same under the name the SDKs read.
    /// </summary>
    public long CreditsUsed => TotalCredits;
}
