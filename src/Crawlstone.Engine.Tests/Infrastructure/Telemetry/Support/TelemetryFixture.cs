using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry.Support;

// The host with a listener where its exporter would be
public sealed class TelemetryFixture(PostgresServer server) : FixtureBase(server)
{
    public ExportedLogs Logs { get; } = new();

    public ExportedSpans Spans { get; } = new();

    public ExportedMetrics Metrics { get; } = new();

    protected override void Configure(IWebHostBuilder builder) =>
        builder.ConfigureServices(services =>
        {
            services.ConfigureOpenTelemetryLoggerProvider(logging => logging.AddProcessor(Logs));
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(Spans));
            services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddReader(
                new BaseExportingMetricReader(Metrics)));
        });
}
