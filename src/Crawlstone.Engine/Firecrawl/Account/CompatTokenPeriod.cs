using Crawlstone.Engine.Activity.Summary;

namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// The tokens language models read and wrote in a month.
/// </summary>
/// <param name="Usage">What the key used in the month.</param>
/// <param name="ApiKey">The name of the key, <c>null</c> unless the caller asked for it.</param>
public sealed record CompatTokenPeriod(MonthlyUsage Usage, string? ApiKey) : CompatPeriod(Usage, ApiKey)
{
    /// <summary>
    /// The tokens, under the name Firecrawl documents.
    /// </summary>
    public long TotalTokens => Usage.Tokens;

    /// <summary>
    /// The same under the name the SDKs read.
    /// </summary>
    public long TokensUsed => TotalTokens;
}
