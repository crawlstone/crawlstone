using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics;
using OpenTelemetry;

namespace Flint.Tests.Security.Secrets.Support;

// Every span as an exporter gets it, with all it says
public sealed class FullTrace : BaseProcessor<System.Diagnostics.Activity>
{
    private readonly ConcurrentQueue<System.Diagnostics.Activity> _spans = new();

    // The sites of the tests answer in the same process, and what they say of a request is not Flint's
    public IReadOnlyList<string> Lines => [.. _spans.Where(IsOfFlint).Select(TextOf)];

    // Those of one request and all it led to; other fixtures of the process write here too
    public IReadOnlyList<string> LinesOf(ActivityTraceId trace) =>
        [.. _spans.Where(span => span.TraceId == trace && IsOfFlint(span)).Select(TextOf)];

    public override void OnEnd(System.Diagnostics.Activity data) => _spans.Enqueue(data);

    // The test sites map no routes
    private static bool IsOfFlint(System.Diagnostics.Activity span) =>
        span.Kind is not ActivityKind.Server || span.GetTagItem("http.route") is not null;

    private static string TextOf(System.Diagnostics.Activity span) =>
        string.Join(
            ' ',
            [
                span.OperationName,
                span.DisplayName,
                span.StatusDescription,
                TextOf(span.TagObjects),
                TextOf(span.Baggage),
                .. span.Links.Select(link => TextOf(link.Tags ?? [])),
                .. span.Events.Select(happened => $"{happened.Name} {TextOf(happened.Tags)}")
            ]);

    private static string TextOf<TValue>(IEnumerable<KeyValuePair<string, TValue>> tags) =>
        string.Join(' ', tags.Select(tag => $"{tag.Key}={ValueOf(tag.Value)}"));

    private static string ValueOf(object? value) =>
        value is IEnumerable values and not string
            ? string.Join(',', values.Cast<object?>())
            : $"{value}";
}
