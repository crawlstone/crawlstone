using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Crawlstone.Engine.Tests.Infrastructure.DataProtection.Support;

// Self-signed certificates in the form an environment variable holds them
public static class TestCertificates
{
    public const string Password = "test-certificate-password";

    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static string CreatePkcs12() => CreatePkcs12(Start.AddYears(10));

    public static string CreateExpiredPkcs12() => CreatePkcs12(Start.AddDays(1));

    private static string CreatePkcs12(DateTimeOffset end)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=crawlstone-tests", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(Start, end);

        return Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, Password));
    }

    /// <summary>One whose key can sign, but not encrypt.</summary>
    public static string CreateSigningPkcs12()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=crawlstone-tests", key, HashAlgorithmName.SHA256);
        using var certificate = request.CreateSelfSigned(Start, Start.AddYears(10));

        return Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, Password));
    }

    public static string ThumbprintOf(string pkcs12)
    {
        using var certificate = X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(pkcs12), Password);

        return certificate.Thumbprint;
    }
}
