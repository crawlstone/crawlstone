using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Crawlstone.Engine.Tests.Testing.Site;

// Self-signed, so a client refuses it unless told to skip the check
public static class SiteCertificate
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static X509Certificate2 Create()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=crawlstone-test-site", key, HashAlgorithmName.SHA256);
        using var certificate = request.CreateSelfSigned(Start, Start.AddYears(10));

        // Kestrel can't use a key that only lives beside its certificate on every platform
        return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pkcs12), null);
    }
}
