using System.Diagnostics;
using System.Diagnostics.Metrics;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Extraction.Conversation;

// Never a prompt, a page or an answer
internal static class ExtractionTelemetry
{
    private const string Name = "Crawlstone.Extraction";

    private static readonly Meter Meter = new(Name);

    private static readonly ActivitySource Source = new(Name);

    private static readonly Counter<long> Tokens = Meter.CreateCounter<long>("crawlstone.llm.tokens");

    public static System.Diagnostics.Activity? Start(string kind, string model) =>
        Source
            .StartActivity("extract.llm")
            ?.SetTag("crawlstone.kind", kind)
            .SetTag("crawlstone.model", model);

    // Also for a call whose answer is of no use, since it cost as much
    public static void Count(ModelUsage usage)
    {
        Tokens.Add(usage.Input, new KeyValuePair<string, object?>("direction", "input"));
        Tokens.Add(usage.Output, new KeyValuePair<string, object?>("direction", "output"));
    }

    public static void Ended(System.Diagnostics.Activity? span, ModelUsage usage)
    {
        span?.SetTag("crawlstone.tokens.input", usage.Input);
        span?.SetTag("crawlstone.tokens.output", usage.Output);
    }

    public static void Failed(System.Diagnostics.Activity? span, Exception exception)
    {
        if (exception is OperationCanceledException) return;

        var code = (exception as CrawlstoneException)?.Error.Code ?? ErrorCode.Internal;
        span?.SetTag("crawlstone.outcome", ErrorCatalog.Of(code).Code);
        span?.SetStatus(ActivityStatusCode.Error);
    }
}
