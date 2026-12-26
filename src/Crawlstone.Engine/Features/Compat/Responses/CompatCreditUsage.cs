using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The answer about the credits left.
/// Crawlstone has no credits, so there are always plenty for a client that checks before it starts.
/// </summary>
public sealed record CompatCreditUsage
{
    private const int Plenty = 1_000_000_000;

    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// The credits, under Firecrawl's documented names.
    /// </summary>
    public CompatCredits Data { get; } = new(RemainingCredits: Plenty, PlanCredits: Plenty);

    /// <summary>
    /// The credits left, as <c>remaining_credits</c>, which the .NET SDK reads.
    /// </summary>
    [JsonPropertyName("remaining_credits")]
    public int RemainingCredits => Plenty;

    /// <summary>
    /// The credits used, always 0, as <c>total_credits_used</c>, which the .NET SDK reads.
    /// </summary>
    [JsonPropertyName("total_credits_used")]
    public int TotalCreditsUsed => 0;
}
