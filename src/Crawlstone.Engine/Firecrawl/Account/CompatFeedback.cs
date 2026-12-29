namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// The answer to feedback, which Crawlstone reads as little as it keeps it.
/// </summary>
/// <param name="FeedbackId">Unique identifier of this answer.</param>
public sealed record CompatFeedback(Guid FeedbackId)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, so that no client stops over it.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// The credits given back, always 0.
    /// </summary>
    public int CreditsRefunded => 0;

    /// <summary>
    /// Says that nothing came of it.
    /// </summary>
    public string Warning => "Crawlstone keeps no feedback, so it was dropped.";
}
