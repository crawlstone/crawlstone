using System.Diagnostics;
using System.Diagnostics.Metrics;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Scraping;

internal static class ScrapingTelemetry
{
    private const string Name = "Flint.Scraping";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Scrapes = Meter.CreateCounter<long>("flint.scrapes");

    private static readonly Histogram<double> Duration =
        Meter.CreateHistogram<double>("flint.scrape.duration", unit: "s");

    // The host alone: a path can name a person, a query can hold a secret
    public static System.Diagnostics.Activity? Start(Uri url)
    {
        var span = Source.StartActivity("scrape");
        if (url.IsAbsoluteUri) span?.SetTag("server.address", url.IdnHost);

        return span;
    }

    public static void Succeeded(System.Diagnostics.Activity? span, FetchInfo fetch, TimeSpan duration)
    {
        var tags = new TagList
        {
            { "outcome", "ok" },
            { "rung", fetch.Rung.ToString().ToLowerInvariant() },
            { "cache", fetch.Cache.ToString().ToLowerInvariant() }
        };

        Record(span, tags, duration);
    }

    public static void Failed(System.Diagnostics.Activity? span, Exception exception, TimeSpan duration)
    {
        var tags = new TagList
        {
            { "outcome", OutcomeOf(exception) }
        };

        Record(span, tags, duration);
        if (exception is not OperationCanceledException) span?.SetStatus(ActivityStatusCode.Error);
    }

    private static void Record(System.Diagnostics.Activity? span, TagList tags, TimeSpan duration)
    {
        Scrapes.Add(1, tags);
        Duration.Record(duration.TotalSeconds, tags);

        foreach (var (name, value) in tags)
        {
            span?.SetTag($"flint.{name}", value);
        }
    }

    // The codes of the catalog are few, so they can tell the series apart
    private static string OutcomeOf(Exception exception) =>
        exception switch
        {
            OperationCanceledException => "cancelled",
            FlintException failure => ErrorCatalog.Of(failure.Error.Code).Code,
            _ => ErrorCatalog.Of(ErrorCode.Internal).Code
        };
}
