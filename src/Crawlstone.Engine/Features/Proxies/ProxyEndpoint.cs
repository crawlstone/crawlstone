namespace Crawlstone.Engine.Features.Proxies;

/// <summary>A proxy as it is stored; its password only as ciphertext.</summary>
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
    /// <summary>What no two proxies share; an index of the database holds it.</summary>
    public string Key => KeyOf(Host, Port, User);

    public string Address => AddressOf(Host, Port);

    public string Name => Label ?? Address;

    public static string KeyOf(string host, int port, string? user) => $"{AddressOf(host, port)}:{user}";

    public static string AddressOf(string host, int port) =>
        host.Contains(':')
            ? $"[{host}]:{port}"
            : $"{host}:{port}";

    /// <summary>Whether every field a member can change is the same; being enabled is no field of the form.</summary>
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
