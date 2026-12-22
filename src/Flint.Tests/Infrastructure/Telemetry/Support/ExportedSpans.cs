using System.Collections.Concurrent;
using System.Diagnostics;
using OpenTelemetry;

namespace Flint.Tests.Infrastructure.Telemetry.Support;

public sealed class ExportedSpans : BaseProcessor<Activity>
{
    private readonly ConcurrentQueue<Activity> _spans = new();

    public IReadOnlyList<Activity> All => [.. _spans];

    public string Text => string.Join('\n', _spans.SelectMany(TextsOf));

    public override void OnEnd(Activity data) => _spans.Enqueue(data);

    private static IEnumerable<string> TextsOf(Activity span) =>
    [
        $"{span.Source.Name}: {span.DisplayName} {span.StatusDescription}",
        .. span.TagObjects.Select(tag => $"{tag.Key}={tag.Value}"),
        .. span.Events.SelectMany(happened => happened.Tags).Select(tag => $"{tag.Key}={tag.Value}")
    ];
}
