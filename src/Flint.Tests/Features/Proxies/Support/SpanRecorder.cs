using System.Collections.Concurrent;
using System.Diagnostics;

namespace Flint.Tests.Features.Proxies.Support;

// Every span of the process while it lives, with its tags and events
public sealed class SpanRecorder : IDisposable
{
    private readonly ConcurrentQueue<System.Diagnostics.Activity> _spans = new();

    private readonly ActivityListener _listener;

    public SpanRecorder()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _spans.Enqueue
        };

        ActivitySource.AddActivityListener(_listener);
    }

    public string Text => string.Join('\n', _spans.SelectMany(TextsOf));

    private static IEnumerable<string> TextsOf(System.Diagnostics.Activity span) =>
    [
        span.DisplayName,
        $"{span.StatusDescription}",
        .. span.TagObjects.Select(tag => $"{tag.Key}={tag.Value}"),
        .. span.Events.SelectMany(happened => happened.Tags).Select(tag => $"{tag.Key}={tag.Value}")
    ];

    public void Dispose() => _listener.Dispose();
}
