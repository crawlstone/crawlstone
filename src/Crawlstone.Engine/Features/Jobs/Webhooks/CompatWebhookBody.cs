namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>What a webhook receives of a job that was started through the Firecrawl facade.</summary>
public sealed record CompatWebhookBody(
    bool Success,
    string Type,
    Guid Id,
    Guid WebhookId,
    IReadOnlyList<object> Data,
    IReadOnlyDictionary<string, string> Metadata,
    string? Error
);
