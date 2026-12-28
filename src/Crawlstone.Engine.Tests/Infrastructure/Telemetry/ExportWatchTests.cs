using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Tests.Infrastructure.Shutdown.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Time.Testing;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Trace;
using ActivitySource = System.Diagnostics.ActivitySource;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry;

public class ExportWatchTests : UnitTestBase
{
    [Theory]
    [InlineData(OtlpExportProtocol.Grpc)]
    [InlineData(OtlpExportProtocol.HttpProtobuf)]
    public async Task Given_A_Collector_That_Is_Not_There_One_Warning_An_Hour_Tells(OtlpExportProtocol protocol)
    {
        // Arrange
        var time = new FakeTimeProvider();
        var log = new MessageRecorder<ExportWatch>();
        using var watch = new ExportWatch(time, log);
        await watch.StartAsync(Ct);

        // Act
        FailToExport(protocol);
        FailToExport(protocol);
        var first = log.Messages.Count;
        time.Advance(ExportWatch.Pause);
        FailToExport(protocol);

        // Assert
        first.Should().Be(1);
        log.Messages.Should().HaveCount(2);
        log.Messages.Should().OnlyContain(message => message.Contains(TelemetryConfiguration.OtlpEndpointVariable));
    }

    private static void FailToExport(OtlpExportProtocol protocol)
    {
        using var source = new ActivitySource(nameof(ExportWatchTests));
        using var tracing = Sdk.CreateTracerProviderBuilder()
            .AddSource(source.Name)
            .AddOtlpExporter(options =>
            {
                options.Protocol = protocol;
                options.Endpoint = new Uri($"http://127.0.0.1:{DeadPorts.Next()}/v1/traces");
            })
            .Build();

        source.StartActivity("work")!.Dispose();
        tracing.ForceFlush();
    }
}
