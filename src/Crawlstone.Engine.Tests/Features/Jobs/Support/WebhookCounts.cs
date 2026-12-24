using System.Diagnostics.Metrics;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

// What the webhooks' counter was told of one state since then, by every job of this process
public sealed class WebhookCounts : IDisposable
{
    private readonly MeterListener _listener = new();

    private long _count;

    public WebhookCounts(string state)
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Name == "crawlstone.jobs.webhooks") listener.EnableMeasurementEvents(instrument);
        };

        _listener.SetMeasurementEventCallback<long>((_, count, tags, _) =>
        {
            if (Equals(tags[0].Value, state)) Interlocked.Add(ref _count, count);
        });

        _listener.Start();
    }

    public long Count => Interlocked.Read(ref _count);

    public void Dispose() => _listener.Dispose();
}
