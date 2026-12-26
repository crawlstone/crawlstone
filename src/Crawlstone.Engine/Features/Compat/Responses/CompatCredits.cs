using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// Credits under Firecrawl's documented names.
/// </summary>
/// <param name="RemainingCredits">The credits left.</param>
/// <param name="PlanCredits">The credits of the plan.</param>
public sealed record CompatCredits(int RemainingCredits, int PlanCredits)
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
