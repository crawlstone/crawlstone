using System.Collections.Concurrent;
using OpenTelemetry;
using OpenTelemetry.Metrics;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry.Support;

// Each series of the last collection as `meter/instrument key=value ...`
public sealed class ExportedMetrics : BaseExporter<Metric>
{
    private readonly ConcurrentDictionary<string, byte> _series = new();

    public IReadOnlyCollection<string> Series => [.. _series.Keys];

    public override ExportResult Export(in Batch<Metric> batch)
    {
        foreach (var metric in batch)
        {
            foreach (var point in metric.GetMetricPoints())
            {
                _series[$"{metric.MeterName}/{metric.Name}{TagsOf(point)}"] = 0;
            }
        }

        return ExportResult.Success;
    }

    private static string TagsOf(MetricPoint point)
    {
        List<string> tags = [];

        foreach (var (name, value) in point.Tags)
        {
            tags.Add($" {name}={value}");
        }

        return string.Concat(tags);
    }
}
