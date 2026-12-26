using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Crawlstone.Engine.Features.Proxies;

/// <summary>
/// Encrypts the passwords of proxies, so neither an event nor a document holds one in clear.
/// </summary>
public sealed class ProxySecrets(IDataProtectionProvider dataProtection)
{
    private readonly IDataProtector _protector = dataProtection.CreateProtector("Crawlstone.Proxies");

    public string? Protect(string? password) =>
        string.IsNullOrEmpty(password)
            ? null
            : _protector.Protect(password);

    /// <summary>
    /// Decrypts the password of a proxy.
    /// </summary>
    /// <param name="ciphertext">The stored password, <c>null</c> for none.</param>
    /// <returns>The password, or <c>null</c> without one and when the key that encrypted it is lost.</returns>
    public string? Unprotect(string? ciphertext)
    {
        if (ciphertext is null) return null;

        try
        {
            return _protector.Unprotect(ciphertext);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
