using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>Credits as Firecrawl documents them.</summary>
public sealed record CompatCredits(int RemainingCredits, int PlanCredits)
{
    // Null means that no billing period runs
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateTimeOffset? BillingPeriodStart => null;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateTimeOffset? BillingPeriodEnd => null;
}
