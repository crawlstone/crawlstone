using System.Collections.Concurrent;
using System.Diagnostics.Metrics;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// The climbs counted in the flow of the test that made it, not those of tests beside it
public sealed class EscalationRecorder : IDisposable
{
    private readonly AsyncLocal<bool> _isOwn = new();

    private readonly MeterListener _listener = new();

    private readonly ConcurrentQueue<string> _climbs = new();

    public EscalationRecorder()
    {
        _isOwn.Value = true;
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Name == "crawlstone.ladder.escalations") listener.EnableMeasurementEvents(instrument);
        };

        _listener.SetMeasurementEventCallback<long>(Record);
        _listener.Start();
    }

    // As `from reason`
    public IReadOnlyList<string> Climbs => [.. _climbs];

    private void Record(
        Instrument instrument, long count, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state)
    {
        if (_isOwn.Value) _climbs.Enqueue($"{tags[0].Value} {tags[1].Value}");
    }

    public void Dispose() => _listener.Dispose();
}
