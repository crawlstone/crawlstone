using System.Diagnostics.Metrics;

namespace Flint.Features.Proxies;

internal static class ProxiesTelemetry
{
    private static readonly Meter Meter = new("Flint.Proxies");

    private static readonly Gauge<int> Healthy = Meter.CreateGauge<int>(
        "flint.proxies.healthy", description: "Proxies that are enabled and don't rest");

    public static void RecordHealthy(int count) => Healthy.Record(count);
}
