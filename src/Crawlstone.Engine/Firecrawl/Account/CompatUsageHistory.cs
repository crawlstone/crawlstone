namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// What the calling key used, by calendar month, the oldest first.
/// </summary>
/// <param name="Periods">The months the request log still knows.</param>
public sealed record CompatUsageHistory<T>(IReadOnlyList<T> Periods) where T : CompatPeriod
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;
}
