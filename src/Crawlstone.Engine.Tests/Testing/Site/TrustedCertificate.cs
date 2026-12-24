using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Crawlstone.Engine.Tests.Testing.Site;

// For 127.0.0.1, and trusted by this process alone: .NET on Linux reads its roots from the folders `SSL_CERT_DIR` names
public static class TrustedCertificate
{
    private const string Variable = "SSL_CERT_DIR";

    private const string SystemFolder = "/etc/ssl/certs";

    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly X509Certificate2 Certificate = Create();

    public static X509Certificate2 Value => On(OperatingSystem.IsLinux());

    // Before the first connection over TLS, which reads the roots and keeps the folders
    [ModuleInitializer]
    internal static void Trust()
    {
        if (!OperatingSystem.IsLinux()) return;

        var folder = Directory.CreateTempSubdirectory("crawlstone-trusted-");
        var known = Environment.GetEnvironmentVariable(Variable) ?? SystemFolder;

        File.WriteAllText(Path.Combine(folder.FullName, "proxy.pem"), Certificate.ExportCertificatePem());
        SetVariable(Variable, $"{known}{Path.PathSeparator}{folder.FullName}", overwrite: 1);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => folder.Delete(recursive: true);
    }

    internal static X509Certificate2 On(bool isLinux) =>
        isLinux
            ? Certificate
            : throw new PlatformNotSupportedException(
                "This test needs Linux: only there can the tests trust a certificate without a change to the machine.");

    // .NET keeps a copy of the environment to itself, and the roots are found by OpenSSL's side of it
    [DllImport("libc", EntryPoint = "setenv", CharSet = CharSet.Ansi)]
    private static extern int SetVariable(string name, string value, int overwrite);

    private static X509Certificate2 Create()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);

        var request = new CertificateRequest("CN=crawlstone-test-proxy", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(names.Build());
        using var certificate = request.CreateSelfSigned(Start, Start.AddYears(10));

        return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pkcs12), null);
    }
}
