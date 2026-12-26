using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Crawlstone.Tests.Infrastructure.DataProtection.Support;

// Self-signed certificates in the form an environment variable holds them
public static class TestCertificates
{
    public const string Password = "test-certificate-password";

    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static string CreatePkcs12()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=crawlstone-tests", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(Start, Start.AddYears(10));

        return Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, Password));
    }
}
