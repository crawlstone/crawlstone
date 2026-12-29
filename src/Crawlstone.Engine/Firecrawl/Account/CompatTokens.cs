using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// Tokens under Firecrawl's documented names.
/// </summary>
/// <param name="RemainingTokens">The tokens left.</param>
/// <param name="PlanTokens">The tokens of the plan.</param>
public sealed record CompatTokens(int RemainingTokens, int PlanTokens)
{
    /// <summary>
    /// The start of the billing period, always <c>null</c> as none runs.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateTimeOffset? BillingPeriodStart => null;

    /// <summary>
    /// The end of the billing period, always <c>null</c> as none runs.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateTimeOffset? BillingPeriodEnd => null;
}
