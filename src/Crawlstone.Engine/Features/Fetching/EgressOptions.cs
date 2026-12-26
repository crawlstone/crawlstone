namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// How outgoing traffic leaves this host.
/// </summary>
public sealed class EgressOptions
{
    public const string Section = "Crawlstone:Egress";

    // The standard variable, read when the setting is empty
    public const string EnvironmentVariable = "HTTPS_PROXY";

    /// <summary>
    /// Address of the forward proxy that is this host's only way out, empty for none.
    /// When empty, <c>HTTPS_PROXY</c> is taken; requests without a pool proxy go through it by CONNECT.
    /// </summary>
    public string? SystemProxy { get; set; }

    /// <summary>
    /// <see cref="SystemProxy"/> as an address, or <c>null</c> when it is empty or no absolute URL.
    /// </summary>
    public Uri? SystemProxyAddress => Uri.TryCreate(SystemProxy, UriKind.Absolute, out var address) ? address : null;
}
