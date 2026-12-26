namespace Crawlstone.Engine.Proxies.ValueObjects;

/// <summary>
/// A proxy as it is stored.
/// </summary>
/// <param name="Id">The id of the proxy.</param>
/// <param name="Label">The name a member gave the proxy, <c>null</c> for none.</param>
/// <param name="Scheme">How Crawlstone talks to the proxy.</param>
/// <param name="Host">The host name or IP address.</param>
/// <param name="Port">The port.</param>
/// <param name="User">The user name, <c>null</c> for none.</param>
/// <param name="PasswordProtected">The password as ciphertext, <c>null</c> for none.</param>
/// <param name="Country">The two-letter country code, <c>null</c> when unknown.</param>
/// <param name="Note">A note of a member, <c>null</c> for none.</param>
/// <param name="Enabled">Whether pages may go through the proxy.</param>
/// <param name="AddedAt">When the proxy was added.</param>
public sealed record ProxyEndpoint(
    Guid Id,
    string? Label,
    ProxyScheme Scheme,
    string Host,
    int Port,
    string? User,
    string? PasswordProtected,
    string? Country,
    string? Note,
    bool Enabled,
    DateTimeOffset AddedAt
)
{
    /// <summary>
    /// What no two proxies share: address and user.
    /// An index of the database holds it.
    /// </summary>
    public string Key => KeyOf(Host, Port, User);

    /// <summary>
    /// Host and port as one text, an IPv6 address in brackets.
    /// </summary>
    public string Address => AddressOf(Host, Port);

    /// <summary>
    /// The label, or else the address.
    /// </summary>
    public string Name => Label ?? Address;

    /// <summary>
    /// The <see cref="Key"/> of a proxy with these fields.
    /// </summary>
    public static string KeyOf(string host, int port, string? user) => $"{AddressOf(host, port)}:{user}";

    /// <summary>
    /// The <see cref="Address"/> of a host and port.
    /// </summary>
    public static string AddressOf(string host, int port) =>
        host.Contains(':')
            ? $"[{host}]:{port}"
            : $"{host}:{port}";

    /// <summary>
    /// Whether every field a member can change is the same; being enabled is no field of the form.
    /// </summary>
    public bool HasFieldsOf(ProxyEndpoint other)
    {
        var switched = this with
        {
            Enabled = other.Enabled
        };

        return switched == other;
    }

    // For a log or an exception, where not even the ciphertext belongs
    public override string ToString() => $"{Scheme} {Address}";
}
