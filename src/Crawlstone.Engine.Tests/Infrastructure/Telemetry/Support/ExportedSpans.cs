using System.Collections.Concurrent;
using System.Diagnostics;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using OpenTelemetry;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry.Support;

public sealed class ExportedSpans : BaseProcessor<System.Diagnostics.Activity>
{
    private readonly ConcurrentQueue<System.Diagnostics.Activity> _spans = new();

    public IReadOnlyList<System.Diagnostics.Activity> All => [.. _spans];

    public string Text => string.Join('\n', _spans.Select(span => $"{span.Source.Name}: {SpanText.Of(span)}"));

    public override void OnEnd(System.Diagnostics.Activity data) => _spans.Enqueue(data);
}
