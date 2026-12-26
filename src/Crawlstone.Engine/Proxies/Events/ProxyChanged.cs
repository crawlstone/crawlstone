using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Proxies.Events;

/// <summary>
/// All fields of a proxy as they are from now on.
/// </summary>
/// <param name="Label">The name a member gave the proxy, <c>null</c> for none.</param>
/// <param name="Scheme">How Crawlstone talks to the proxy.</param>
/// <param name="Host">The host name or IP address.</param>
/// <param name="Port">The port.</param>
/// <param name="User">The user name, <c>null</c> for none.</param>
/// <param name="PasswordProtected">
/// The password as ciphertext, unchanged where the password is, <c>null</c> for none.
/// </param>
/// <param name="Country">The two-letter country code, <c>null</c> when unknown.</param>
/// <param name="Note">A note of a member, <c>null</c> for none.</param>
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
