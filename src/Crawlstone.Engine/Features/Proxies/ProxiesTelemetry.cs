using System.Diagnostics.Metrics;

namespace Crawlstone.Engine.Features.Proxies;

internal static class ProxiesTelemetry
{
    private static readonly Meter Meter = new("Crawlstone.Proxies");

    private static readonly Gauge<int> Healthy = Meter.CreateGauge<int>(
        "crawlstone.proxies.healthy", description: "Proxies that are enabled and don't rest");

    public static void RecordHealthy(int count) => Healthy.Record(count);
}
