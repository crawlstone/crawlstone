using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// The certificate or encryption key that encrypted a secret of the key ring.
/// </summary>
/// <param name="Id">The SHA-1 number of the certificate, or the id of the encryption key.</param>
/// <param name="IsCertificate">Whether it is a certificate.</param>
public sealed record KeyOwner(string Id, bool IsCertificate)
{
    private static readonly XNamespace Signature = "http://www.w3.org/2000/09/xmldsig#";

    /// <summary>
    /// Who encrypted this <c>encryptedSecret</c>, <c>null</c> when neither did.
    /// </summary>
    public static KeyOwner? Of(XElement secret)
    {
        var certificate = secret
            .Descendants(Signature + "X509Certificate")
            .FirstOrDefault();

        if (certificate is not null) return new KeyOwner(ThumbprintOf(certificate.Value), IsCertificate: true);

        return secret.Elements().Select(EncryptionKey.IdOf).FirstOrDefault() is { } id
            ? new KeyOwner(id, IsCertificate: false)
            : null;
    }

    private static string ThumbprintOf(string base64)
    {
        using var certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(base64));
        return certificate.Thumbprint;
    }
}
