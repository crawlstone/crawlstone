namespace Crawlstone.Engine.Features.Proxies;

// Its text holds neither password nor user
/// <summary>
/// A proxy as a member enters it, with its password in clear.
/// </summary>
/// <param name="Scheme">How Crawlstone talks to the proxy.</param>
/// <param name="Host">The host name or IP address.</param>
/// <param name="Port">The port.</param>
public sealed record ProxyDetails(ProxyScheme Scheme, string Host, int Port)
{
    /// <summary>
    /// The user name, <c>null</c> for none.
    /// </summary>
    public string? User { get; init; }

    /// <summary>
    /// The password in clear, <c>null</c> for none.
    /// </summary>
    public string? Password { get; init; }

    /// <summary>
    /// The name a member gave the proxy, <c>null</c> for none.
    /// </summary>
    public string? Label { get; init; }

    /// <summary>
    /// The country code of two letters, such as <c>AT</c>, <c>null</c> when unknown.
    /// </summary>
    public string? Country { get; init; }

    /// <summary>
    /// A note of a member, <c>null</c> for none.
    /// </summary>
    public string? Note { get; init; }

    /// <summary>
    /// What no two proxies share: address and user.
    /// </summary>
    public string Key => ProxyEndpoint.KeyOf(Host, Port, User);

    public override string ToString() => $"{Scheme} {ProxyEndpoint.AddressOf(Host, Port)}";
}
