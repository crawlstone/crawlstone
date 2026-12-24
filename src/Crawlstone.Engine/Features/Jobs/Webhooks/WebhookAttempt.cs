namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>One try to deliver. Without a status the receiver gave no answer, and `Error` says why.</summary>
public sealed record WebhookAttempt(DateTimeOffset At, int? StatusCode, string? Error, long DurationMs);
