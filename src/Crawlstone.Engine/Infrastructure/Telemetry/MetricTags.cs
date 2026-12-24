using System.Diagnostics.Metrics;
using OpenTelemetry.Metrics;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

/// <summary>
/// The tags of meters that would name each host Crawlstone asks: a secret of its callers, and a series per site. What
/// is not listed is left out.
/// </summary>
public static class MetricTags
{
    private static readonly string[] OfHttp =
    [
        "http.request.method",
        "http.response.status_code",
        "http.connection.state",
        "network.protocol.version",
        "error.type"
    ];

    // Its pools are named after the connection string
    private static readonly string[] OfNpgsql = ["state"];

    public static MetricStreamConfiguration? Limit(Instrument instrument) =>
        instrument.Meter.Name switch
        {
            "System.Net.Http" or "System.Net.NameResolution" => Only(instrument, OfHttp),
            "Npgsql" => Only(instrument, OfNpgsql),
            _ => null
        };

    // Keeps the buckets a histogram advises, which a stream of its own would replace
    private static MetricStreamConfiguration Only(Instrument instrument, string[] tags) =>
        instrument is Histogram<double> { Advice.HistogramBucketBoundaries: { } boundaries }
            ? new ExplicitBucketHistogramConfiguration
            {
                Boundaries = [.. boundaries],
                TagKeys = tags
            }
            : new MetricStreamConfiguration
            {
                TagKeys = tags
            };
}
