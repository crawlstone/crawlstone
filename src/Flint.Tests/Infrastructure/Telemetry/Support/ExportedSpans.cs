using System.Collections.Concurrent;
using System.Diagnostics;
using Flint.Tests.Security.Secrets.Support;
using OpenTelemetry;

namespace Flint.Tests.Infrastructure.Telemetry.Support;

public sealed class ExportedSpans : BaseProcessor<Activity>
{
    private readonly ConcurrentQueue<Activity> _spans = new();

    public IReadOnlyList<Activity> All => [.. _spans];

    public string Text => string.Join('\n', _spans.Select(span => $"{span.Source.Name}: {SpanText.Of(span)}"));

    public override void OnEnd(Activity data) => _spans.Enqueue(data);
}
