using Crawlstone.Engine.Features.Jobs.Webhooks;

namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>One event of a job's webhook, without anything of the receiver.</summary>
public sealed record DeliveryRow(
    int Number,
    WebhookEvent Event,
    Uri? Page,
    WebhookDeliveryState State,
    int Tries,
    string Answer,
    DateTimeOffset? NextTryAt
);
