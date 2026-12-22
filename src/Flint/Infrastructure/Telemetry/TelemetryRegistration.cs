using System.Reflection;
using JasperFx.OpenTelemetry;
using Marten;
using Microsoft.Extensions.Logging.Console;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Wolverine.Runtime;

namespace Flint.Infrastructure.Telemetry;

public static class TelemetryRegistration
{
    // The standard variable that switches the export on; the exporter reads it and the other OTEL_* ones itself
    public const string OtlpEndpointVariable = "OTEL_EXPORTER_OTLP_ENDPOINT";

    public const string ServiceName = "flint";

    // A feature's own ActivitySource and Meter are named Flint.<Feature>, which these patterns take in
    private const string FlintInstruments = "Flint.*";

    // The name of Marten's activity source and of its meter
    private const string MartenInstruments = "Marten";

    // Wolverine names its meter `Wolverine:<ServiceName>`, which follows the application assembly
    private const string WolverineMeters = "Wolverine:*";

    // The runtime's own meter: collections, thread pool, exceptions
    private const string RuntimeMeter = "System.Runtime";

    private static readonly string? Version = typeof(TelemetryRegistration).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
        .InformationalVersion;

    extension(WebApplicationBuilder builder)
    {
        // Traces, metrics and logs of the host and its libraries, exported over OTLP once an endpoint is configured
        public WebApplicationBuilder AddFlintTelemetry()
        {
            var telemetry = builder.Services
                .AddOpenTelemetry()
                .ConfigureResource(resource => Describe(resource, builder.Environment))
                .WithTracing(AddSources)
                .WithMetrics(AddMeters)
                .WithLogging();

            builder.Services.ConfigureMarten(TrackMarten);
            if (builder.Environment.IsProduction()) builder.Logging.AddJsonConsole(DescribeLogs);
            if (IsExportConfigured(builder.Configuration)) telemetry.UseOtlpExporter();

            return builder;
        }
    }

    // Without an endpoint nothing leaves the process, so a run without a collector logs no failed exports
    public static bool IsExportConfigured(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[OtlpEndpointVariable]);

    // The environment variables come last, so OTEL_SERVICE_NAME and OTEL_RESOURCE_ATTRIBUTES win
    private static void Describe(ResourceBuilder resource, IHostEnvironment environment)
    {
        KeyValuePair<string, object>[] attributes =
        [
            new("deployment.environment.name", environment.EnvironmentName.ToLowerInvariant())
        ];

        resource
            .AddService(serviceName: ServiceName, serviceVersion: Version)
            .AddAttributes(attributes)
            .AddEnvironmentVariableDetector();
    }

    // Without scopes, which hold the path of the request and with it the token of a file
    private static void DescribeLogs(JsonConsoleFormatterOptions logs)
    {
        logs.IncludeScopes = false;
        logs.UseUtcTimestamp = true;
        logs.TimestampFormat = "O";
    }

    // The redaction comes first, so every exporter added after it receives redacted spans only
    private static void AddSources(TracerProviderBuilder tracing) =>
        tracing
            .AddProcessor(new SpanRedaction())
            .AddAspNetCoreInstrumentation(options => options.Filter = IsNoProbe)
            .AddHttpClientInstrumentation()
            .AddNpgsql()
            .AddSource(WolverineTracing.ActivitySource.Name, MartenInstruments, FlintInstruments);

    // An orchestrator asks every few seconds, and nobody looks at the answers
    private static bool IsNoProbe(HttpContext context) => !context.Request.Path.StartsWithSegments("/health");

    private static void AddMeters(MeterProviderBuilder metrics) =>
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddNpgsqlInstrumentation()
            .AddMeter(WolverineMeters, MartenInstruments, RuntimeMeter, FlintInstruments)
            .AddView(MetricTags.Limit);

    // A span per session's connection, and a counter of appended events by type
    private static void TrackMarten(StoreOptions options)
    {
        options.OpenTelemetry.TrackConnections = TrackLevel.Normal;
        options.OpenTelemetry.TrackEventCounters();
    }
}
