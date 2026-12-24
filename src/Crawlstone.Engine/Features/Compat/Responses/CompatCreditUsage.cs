using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// Crawlstone has no credits, so there are always plenty left for a client that checks before it starts.
/// </summary>
public sealed record CompatCreditUsage
{
    private const int Plenty = 1_000_000_000;

    public bool Success => true;

    public CompatCredits Data { get; } = new(RemainingCredits: Plenty, PlanCredits: Plenty);

    // The .NET SDK reads these instead of what Firecrawl documents
    [JsonPropertyName("remaining_credits")]
    public int RemainingCredits => Plenty;

    [JsonPropertyName("total_credits_used")]
    public int TotalCreditsUsed => 0;
}
