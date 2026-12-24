namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>Deliveries of a job that go out at the same time, for whoever has the `Hold` on its lane.</summary>
internal sealed record WebhookBatch(Guid Hold, Job Job, IReadOnlyList<WebhookDelivery> Deliveries);
