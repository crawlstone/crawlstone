using System.Diagnostics.Tracing;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

/// <summary>Hears each warning and error of the OTLP exporter.</summary>
internal sealed class ExporterEvents(Action<EventWrittenEventArgs> tell) : EventListener
{
    private const string Exporter = "OpenTelemetry-Exporter-OpenTelemetryProtocol";

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name == Exporter) EnableEvents(eventSource, EventLevel.Warning);
    }

    // The base class can call this before the constructor of this one ran
    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        if (eventData.EventSource.Name == Exporter) tell?.Invoke(eventData);
    }
}
