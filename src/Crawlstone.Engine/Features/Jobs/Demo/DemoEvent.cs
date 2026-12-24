using Crawlstone.Engine.Features.Jobs.Webhooks;

namespace Crawlstone.Engine.Features.Jobs.Demo;

// One thing a demo job told its webhook
internal sealed record DemoEvent(int Number, WebhookEvent Event, Guid? PageId, DateTimeOffset At);
