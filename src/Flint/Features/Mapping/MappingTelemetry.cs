using System.Diagnostics;
using System.Diagnostics.Metrics;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Mapping;

internal static class MappingTelemetry
{
    private const string Name = "Flint.Mapping";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Maps = Meter.CreateCounter<long>("flint.maps");

    private static readonly Histogram<double> Duration =
        Meter.CreateHistogram<double>("flint.map.duration", unit: "s");

    // The host alone: a path can name a person, a query can hold a secret
    public static System.Diagnostics.Activity? Start(Uri url)
    {
        var span = Source.StartActivity("map");
        span?.SetTag("server.address", url.IdnHost);

        return span;
    }

    public static void Succeeded(System.Diagnostics.Activity? span, int links, TimeSpan duration)
    {
        span?.SetTag("flint.links", links);
        Record(span, "ok", duration);
    }

    public static void Failed(System.Diagnostics.Activity? span, Exception exception, TimeSpan duration)
    {
        Record(span, OutcomeOf(exception), duration);
        if (exception is not OperationCanceledException) span?.SetStatus(ActivityStatusCode.Error);
    }

    private static void Record(System.Diagnostics.Activity? span, string outcome, TimeSpan duration)
    {
        var tag = KeyValuePair.Create<string, object?>("outcome", outcome);

        Maps.Add(1, tag);
        Duration.Record(duration.TotalSeconds, tag);
        span?.SetTag("flint.outcome", outcome);
    }

    private static string OutcomeOf(Exception exception) =>
        exception switch
        {
            OperationCanceledException => "cancelled",
            FlintException failure => ErrorCatalog.Of(failure.Error.Code).Code,
            _ => ErrorCatalog.Of(ErrorCode.Internal).Code
        };
}
