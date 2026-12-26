namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// A failure as both APIs report it.
/// </summary>
/// <param name="Code">What kind of failure it is.</param>
/// <param name="Message">What the caller reads, so it never quotes an exception.</param>
public sealed record CrawlstoneError(ErrorCode Code, string Message)
{
    /// <summary>
    /// The messages by field name, for a validation failure, <c>null</c> otherwise.
    /// </summary>
    public IReadOnlyDictionary<string, string[]>? Details { get; init; }

    /// <summary>
    /// How long the caller waits before a retry, sent as <c>Retry-After</c>, <c>null</c> for none.
    /// </summary>
    public TimeSpan? RetryAfter { get; init; }

    /// <summary>
    /// Whether no model or search provider is set up, which <c>/v2</c> answers with 400 instead of 503.
    /// </summary>
    public bool NotConfigured { get; init; }
}
