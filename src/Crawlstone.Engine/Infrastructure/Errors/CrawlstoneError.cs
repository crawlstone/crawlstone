namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>A failure as both APIs report it. The caller reads the message, so it never quotes an exception.</summary>
public sealed record CrawlstoneError(ErrorCode Code, string Message)
{
    // Field to messages, for validation
    public IReadOnlyDictionary<string, string[]>? Details { get; init; }

    // Sent as Retry-After, for rate_limited
    public TimeSpan? RetryAfter { get; init; }

    // No model or search provider is set up, which the compat facade answers 400 instead of 503
    public bool NotConfigured { get; init; }
}
