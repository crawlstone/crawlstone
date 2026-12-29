namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// The answer about the tokens left.
/// Crawlstone has no plans, so there are always plenty for a client that checks before it starts.
/// </summary>
public sealed record CompatTokenUsage
{
    private const int Plenty = 1_000_000_000;

    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// The tokens, under Firecrawl's documented names.
    /// </summary>
    public CompatTokens Data { get; } = new(RemainingTokens: Plenty, PlanTokens: Plenty);
}
