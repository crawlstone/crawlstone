using System.Collections.Concurrent;
using System.Diagnostics;
using OpenTelemetry;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

// Every span as an exporter gets it, with all it says
public sealed class FullTrace : BaseProcessor<System.Diagnostics.Activity>
{
    private readonly ConcurrentQueue<System.Diagnostics.Activity> _spans = new();

    // The sites of the tests answer in the same process, and what they say of a request is not Crawlstone's
    public IReadOnlyList<string> Lines => [.. _spans.Where(IsOfCrawlstone).Select(SpanText.Of)];

    // Those of one request and all it led to; other fixtures of the process write here too
    public IReadOnlyList<string> LinesOf(ActivityTraceId trace) =>
        [.. _spans.Where(span => span.TraceId == trace && IsOfCrawlstone(span)).Select(SpanText.Of)];

    public override void OnEnd(System.Diagnostics.Activity data) => _spans.Enqueue(data);

    // The test sites map no routes and listen on ports of their own. Crawlstone answers in memory, as if on port 80
    private static bool IsOfCrawlstone(System.Diagnostics.Activity span) =>
        span.Kind is not ActivityKind.Server
        || span.GetTagItem("http.route") is not null
        || span.GetTagItem("server.port") is 80;
}
