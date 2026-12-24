using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Crawlstone.Engine.Features.Proxies;

/// <summary>Encrypts the passwords of proxies, so neither an event nor a document holds one in clear.</summary>
public sealed class ProxySecrets(IDataProtectionProvider dataProtection)
{
    private readonly IDataProtector _protector = dataProtection.CreateProtector("Crawlstone.Proxies");

    public string? Protect(string? password) =>
        string.IsNullOrEmpty(password)
            ? null
            : _protector.Protect(password);

    /// <summary>Null without a password, and also when the key that encrypted it is lost.</summary>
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
