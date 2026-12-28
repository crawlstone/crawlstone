using System.Diagnostics;
using System.Diagnostics.Metrics;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Search.Pipeline;

// Neither a query nor the address of a hit is ever a tag
internal static class SearchTelemetry
{
    private const string Name = "Crawlstone.Search";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Requests = Meter.CreateCounter<long>("crawlstone.search.requests");

    public static System.Diagnostics.Activity? Start(SearchRequest request)
    {
        var span = Source.StartActivity("search");
        span?.SetTag("crawlstone.sources", string.Join(',', request.Sources).ToLowerInvariant());

        return span;
    }

    public static void Succeeded(System.Diagnostics.Activity? span, SearchProviderKind provider)
    {
        span?.SetTag("crawlstone.provider", provider.ToString().ToLowerInvariant());
        span?.SetTag("crawlstone.outcome", "ok");
    }

    public static void Failed(System.Diagnostics.Activity? span, Exception exception)
    {
        var outcome = exception switch
        {
            OperationCanceledException => "cancelled",
            CrawlstoneException failure => ErrorCatalog.Of(failure.Error.Code).Code,
            _ => ErrorCatalog.Of(ErrorCode.Internal).Code
        };

        span?.SetTag("crawlstone.outcome", outcome);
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
