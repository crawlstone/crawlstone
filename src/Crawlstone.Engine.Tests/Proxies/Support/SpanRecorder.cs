using System.Collections.Concurrent;
using System.Diagnostics;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

namespace Crawlstone.Engine.Tests.Proxies.Support;

// Every span of the process while it lives, with all it says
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

    public string Text => string.Join('\n', _spans.Select(SpanText.Of));

    public void Dispose() => _listener.Dispose();
}
