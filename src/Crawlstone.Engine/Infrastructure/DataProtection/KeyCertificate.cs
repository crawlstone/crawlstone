using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Crawlstone.Engine.Infrastructure.DataProtection;

// A PKCS#12 certificate with its private key, as base64 text so it fits an environment variable
public sealed class KeyCertificate
{
    public string Pkcs12 { get; set; } = "";

    public string? Password { get; set; }

    // Opens the certificate, or says why it does not open; no message quotes the certificate or the password
    public bool TryOpen([NotNullWhen(true)] out X509Certificate2? certificate, [NotNullWhen(false)] out string? problem)
    {
        certificate = null;
        problem = null;

        if (!TryLoad(out var loaded))
        {
            problem = "the value is no base64 PKCS#12 certificate, or its password is wrong";
            return false;
        }

        if (!loaded.HasPrivateKey)
        {
            loaded.Dispose();
            problem = "the certificate holds no private key to decrypt the keys with";
            return false;
        }

        if (loaded.PublicKey.GetRSAPublicKey() is null)
        {
            loaded.Dispose();
            problem = "the certificate has no RSA key, the only kind that can encrypt the keys";
            return false;
        }

        certificate = loaded;
        return true;
    }

    private bool TryLoad([NotNullWhen(true)] out X509Certificate2? certificate)
    {
        try
        {
            certificate = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(Pkcs12), Password);
            return true;
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            certificate = null;
            return false;
        }
    }
}
