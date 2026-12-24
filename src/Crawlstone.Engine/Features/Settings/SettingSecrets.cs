using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>Encrypts the secrets among the settings, so the database never holds one in clear.</summary>
public sealed class SettingSecrets(IDataProtectionProvider dataProtection)
{
    private readonly IDataProtector _protector = dataProtection.CreateProtector("Crawlstone.Settings");

    public string Protect(string secret) => _protector.Protect(secret);

    /// <summary>Null when the key that encrypted it is lost or the text is no ciphertext.</summary>
    public string? Unprotect(string ciphertext)
    {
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
