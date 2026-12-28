using System.Diagnostics.Tracing;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

// The exporter tells of this on its own event source alone
/// <summary>
/// Logs that nothing arrives at the collector, at the first failure and once an hour while they go on.
/// </summary>
public sealed partial class ExportWatch(TimeProvider time, ILogger<ExportWatch> logger) : IHostedService, IDisposable
{
    public static readonly TimeSpan Pause = TimeSpan.FromHours(1);

    private readonly Lock _lock = new();

    private DateTimeOffset? _toldAt;

    private ExporterEvents? _events;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _events = new ExporterEvents(Tell);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();
        return Task.CompletedTask;
    }

    // By the name of the event alone: its text can hold an address or a header
    public void Tell(EventWrittenEventArgs failure)
    {
        lock (_lock)
        {
            var now = time.GetUtcNow();
            if (now - _toldAt < Pause) return;

            _toldAt = now;
        }

        LogFailed(TelemetryConfiguration.OtlpEndpointVariable, failure.EventName);
    }

    public void Dispose()
    {
        _events?.Dispose();
        _events = null;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Telemetry does not reach the collector: check {Setting} and whether it answers ({Event})")]
    private partial void LogFailed(string setting, string? @event);
}
