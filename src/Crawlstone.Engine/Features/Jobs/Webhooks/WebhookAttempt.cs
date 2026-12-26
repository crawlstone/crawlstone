namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// One try to deliver an event.
/// </summary>
/// <param name="At">When the outcome of the try was recorded.</param>
/// <param name="StatusCode">The HTTP status the receiver answered with, <c>null</c> without an answer.</param>
/// <param name="Error">Why the try failed, <c>null</c> when it was delivered.</param>
/// <param name="DurationMs">How long the try took, in milliseconds.</param>
public sealed record WebhookAttempt(DateTimeOffset At, int? StatusCode, string? Error, long DurationMs);
