namespace Crawlstone.Engine.Features.Jobs.Webhooks;

// Deliveries of a job that go out at the same time, for whoever has the `Hold` on its lane
internal sealed record WebhookBatch(Guid Hold, Job Job, IReadOnlyList<WebhookDelivery> Deliveries);
