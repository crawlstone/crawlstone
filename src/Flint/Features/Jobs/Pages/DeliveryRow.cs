using Flint.Features.Jobs.Webhooks;

namespace Flint.Features.Jobs.Pages;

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
