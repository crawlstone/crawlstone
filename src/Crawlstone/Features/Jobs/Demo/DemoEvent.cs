using Crawlstone.Features.Jobs.Webhooks;

namespace Crawlstone.Features.Jobs.Demo;

// One thing a demo job told its webhook
internal sealed record DemoEvent(int Number, WebhookEvent Event, Guid? PageId, DateTimeOffset At);
