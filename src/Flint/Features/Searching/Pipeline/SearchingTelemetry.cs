using System.Diagnostics;
using System.Diagnostics.Metrics;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Searching.Pipeline;

/// <summary>Spans and counts of searches. Neither a query nor an address of a hit is ever a tag.</summary>
internal static class SearchingTelemetry
{
    private const string Name = "Flint.Searching";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Requests = Meter.CreateCounter<long>("flint.search.requests");

    public static System.Diagnostics.Activity? Start(SearchRequest request)
    {
        var span = Source.StartActivity("search");
        span?.SetTag("flint.sources", string.Join(',', request.Sources).ToLowerInvariant());

        return span;
    }

    public static void Succeeded(System.Diagnostics.Activity? span, SearchProviderKind provider)
    {
        span?.SetTag("flint.provider", provider.ToString().ToLowerInvariant());
        span?.SetTag("flint.outcome", "ok");
    }

    public static void Failed(System.Diagnostics.Activity? span, Exception exception)
    {
        var outcome = exception switch
        {
            OperationCanceledException => "cancelled",
            FlintException failure => ErrorCatalog.Of(failure.Error.Code).Code,
            _ => ErrorCatalog.Of(ErrorCode.Internal).Code
        };

        span?.SetTag("flint.outcome", outcome);
        if (exception is not OperationCanceledException) span?.SetStatus(ActivityStatusCode.Error);
    }

    public static void ProviderCalled(SearchProviderKind provider, string outcome)
    {
        var tags = new TagList
        {
            { "provider", provider.ToString().ToLowerInvariant() },
            { "outcome", outcome.ToLowerInvariant() }
        };

        Requests.Add(1, tags);
    }
}
