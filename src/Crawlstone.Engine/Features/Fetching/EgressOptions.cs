namespace Crawlstone.Engine.Features.Fetching;

public sealed class EgressOptions
{
    public const string Section = "Crawlstone:Egress";

    // The standard variable, read when the setting is empty
    public const string EnvironmentVariable = "HTTPS_PROXY";

    // The forward proxy that is this host's only way out; "direct" goes through it by CONNECT
    public string? SystemProxy { get; set; }

    public Uri? SystemProxyAddress => Uri.TryCreate(SystemProxy, UriKind.Absolute, out var address) ? address : null;

    public bool IsValid =>
        string.IsNullOrEmpty(SystemProxy)
        || SystemProxyAddress is { Scheme: "http" or "https", Host.Length: > 0 };
}
