namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>Events that were given up together, without a try of their own at the end.</summary>
internal sealed record WebhookLoss(int Count, string Reason);
