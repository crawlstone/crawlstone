namespace Crawlstone.Engine.Features.Jobs.Webhooks;

// Events that were given up together, without a try of their own at the end
internal sealed record WebhookLoss(int Count, string Reason);
