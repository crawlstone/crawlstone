using System.Collections.Concurrent;
using OpenTelemetry;

namespace Flint.Tests.Features.Jobs.Support;

// Every span of an instance that has ended
public sealed class SpanRecorder : BaseProcessor<System.Diagnostics.Activity>
{
    private readonly ConcurrentQueue<System.Diagnostics.Activity> _spans = new();

    public IReadOnlyList<string> Names => [.. _spans.Select(span => span.OperationName)];

    // Everything they say, but for those of the test site, which runs in the same process
    public IReadOnlyList<string> Texts =>
    [
        .. _spans
            .Where(span => span.Kind is not System.Diagnostics.ActivityKind.Server)
            .Select(span => $"{span.DisplayName} {string.Join(' ', span.TagObjects)}")
    ];

    public override void OnEnd(System.Diagnostics.Activity data) => _spans.Enqueue(data);
}
