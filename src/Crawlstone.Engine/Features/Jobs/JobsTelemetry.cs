using System.Diagnostics;
using System.Diagnostics.Metrics;
using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Features.Jobs.Webhooks;

namespace Crawlstone.Engine.Features.Jobs;

internal static class JobsTelemetry
{
    private const string Name = "Crawlstone.Jobs";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Pages = Meter.CreateCounter<long>("crawlstone.jobs.pages");

    private static readonly Counter<long> Webhooks = Meter.CreateCounter<long>("crawlstone.jobs.webhooks");

    private static readonly Gauge<int> Active = Meter.CreateGauge<int>("crawlstone.jobs.active");

    public static System.Diagnostics.Activity? StartPage(Uri url) => Start("job.page", url);

    /// <summary>One try to deliver to a webhook.</summary>
    public static System.Diagnostics.Activity? StartWebhook(Uri url) => Start("job.webhook", url);

    public static void RecordActive(int count) => Active.Record(count);

    /// <summary>Counts the tries to deliver; one that stays `pending` is tried again.</summary>
    public static void Delivered(IReadOnlyList<WebhookDelivery> deliveries)
    {
        foreach (var delivery in deliveries)
        {
            Count(delivery.State, 1);
        }
    }

    /// <summary>Counts events that were given up without another try.</summary>
    public static void GivenUp(int count) => Count(WebhookDeliveryState.GivenUp, count);

    private static void Count(WebhookDeliveryState state, int count) =>
        Webhooks.Add(count, new KeyValuePair<string, object?>("state", state.ToString().ToLowerInvariant()));

    /// <summary>Counts the pages that came to their end.</summary>
    public static void Changed(JobChange change)
    {
        foreach (var page in change.Pages)
        {
            if (page.State is JobPageState.Pending or JobPageState.Dispatched) continue;

            Pages.Add(1, new KeyValuePair<string, object?>("state", page.State.ToString().ToLowerInvariant()));
        }
    }

    // The host alone: a path can name a person, a query can hold a secret
    private static System.Diagnostics.Activity? Start(string name, Uri url)
    {
        var span = Source.StartActivity(name);
        span?.SetTag("server.address", url.IdnHost);

        return span;
    }
}
