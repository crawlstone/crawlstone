using System.Diagnostics;
using System.Diagnostics.Metrics;
using Flint.Features.Jobs.Running;

namespace Flint.Features.Jobs;

internal static class JobsTelemetry
{
    private const string Name = "Flint.Jobs";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Pages = Meter.CreateCounter<long>("flint.jobs.pages");

    private static readonly Gauge<int> Active = Meter.CreateGauge<int>("flint.jobs.active");

    // The host alone: a path can name a person, a query can hold a secret
    public static System.Diagnostics.Activity? StartPage(Uri url)
    {
        var span = Source.StartActivity("job.page");
        span?.SetTag("server.address", url.IdnHost);

        return span;
    }

    public static void RecordActive(int count) => Active.Record(count);

    /// <summary>Counts the pages that came to their end.</summary>
    public static void Changed(JobChange change)
    {
        foreach (var page in change.Pages)
        {
            if (page.State is JobPageState.Pending or JobPageState.Dispatched) continue;

            Pages.Add(1, new KeyValuePair<string, object?>("state", page.State.ToString().ToLowerInvariant()));
        }
    }
}
