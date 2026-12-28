namespace Crawlstone.Engine.Infrastructure.Telemetry;

/// <summary>
/// Checks the OTLP export settings at start, since the exporter ignores wrong ones in silence.
/// </summary>
public static class ExportSettings
{
    private const string Prefix = "OTEL_EXPORTER_OTLP";

    private static readonly string[] Signals = ["", "_TRACES", "_METRICS", "_LOGS"];

    private static readonly string[] Protocols = ["grpc", "http/protobuf"];

    public static void Check(IConfiguration configuration)
    {
        foreach (var signal in Signals)
        {
            CheckEndpoint($"{Prefix}{signal}_ENDPOINT", configuration);
            CheckIsReached($"{Prefix}{signal}_ENDPOINT", configuration);
            CheckProtocol($"{Prefix}{signal}_PROTOCOL", configuration);
        }
    }

    private static void CheckEndpoint(string key, IConfiguration configuration)
    {
        var text = configuration[key];
        if (string.IsNullOrWhiteSpace(text)) return;

        var isWeb = Uri.TryCreate(text, UriKind.Absolute, out var address) && address.Scheme is "http" or "https";
        if (isWeb && address!.Host.Length > 0) return;

        throw new InvalidOperationException(
            $"{key} must be an address that starts with http:// or https://, such as http://collector:4317");
    }

    // The general one switches the export on, those of a signal only lead elsewhere
    private static void CheckIsReached(string key, IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration[key])) return;
        if (TelemetryConfiguration.IsExportConfigured(configuration)) return;

        throw new InvalidOperationException(
            $"{key} counts only beside {TelemetryConfiguration.OtlpEndpointVariable}. Set that one too, or alone");
    }

    private static void CheckProtocol(string key, IConfiguration configuration)
    {
        var text = configuration[key];
        if (string.IsNullOrWhiteSpace(text) || Protocols.Contains(text)) return;

        throw new InvalidOperationException($"{key} is `{text}`. Write {string.Join(" or ", Protocols)}");
    }
}
