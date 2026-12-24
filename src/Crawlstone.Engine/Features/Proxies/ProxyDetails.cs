namespace Crawlstone.Engine.Features.Proxies;

/// <summary>A proxy as a member enters it, with its password in clear; the text of it holds neither.</summary>
public sealed record ProxyDetails(ProxyScheme Scheme, string Host, int Port)
{
    public string? User { get; init; }

    public string? Password { get; init; }

    public string? Label { get; init; }

    // Two letters, such as AT
    public string? Country { get; init; }

    public string? Note { get; init; }

    public string Key => ProxyEndpoint.KeyOf(Host, Port, User);

    public override string ToString() => $"{Scheme} {ProxyEndpoint.AddressOf(Host, Port)}";
}
