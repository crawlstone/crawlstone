namespace Crawlstone.Engine.Features.Proxies;

/// <summary>All fields as they are from now on; the ciphertext stays the same where the password does.</summary>
public sealed record ProxyChanged(
    string? Label,
    ProxyScheme Scheme,
    string Host,
    int Port,
    string? User,
    string? PasswordProtected,
    string? Country,
    string? Note
);
