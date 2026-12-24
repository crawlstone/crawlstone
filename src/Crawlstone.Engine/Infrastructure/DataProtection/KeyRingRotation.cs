using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;
using Marten;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.DataProtection;

/// <summary>
/// Encrypts the keys a replaced certificate encrypted with the current one at start, so that the old one is needed for
/// that start alone. Every secret of the dashboard hangs on these keys, also on those that expired. Crawlstone doesn't
/// start without the certificate of one, unless it was given up.
/// </summary>
public sealed partial class KeyRingRotation(
    IDocumentStore store, IOptions<KeyProtectionOptions> options, IServiceProvider services,
    ILoggerFactory loggers, ILogger<KeyRingRotation> logger) : IHostedLifecycleService
{
    private static readonly XNamespace Protection = "http://schemas.asp.net/2015/03/dataProtection";

    private static readonly XNamespace Signature = "http://www.w3.org/2000/09/xmldsig#";

    // Before any service starts: the settings read their secrets that early, and an unreadable ring gets a new key
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.HasCertificate || !options.Value.Certificate!.TryOpen(out var current, out _)) return;

        using (current)
        {
            await RotateAsync(current, cancellationToken);
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task RotateAsync(X509Certificate2 current, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        var keys = await session.Query<DataProtectionKey>().ToListAsync(cancellationToken);
        var lost = new List<string>();
        var rotated = 0;

        foreach (var key in keys)
        {
            var xml = XElement.Parse(key.Xml);
            var replaced = SecretsOf(xml).Where(secret => !IsOf(secret, current)).ToList();
            if (replaced.Count == 0) continue;

            if (!TryEncryptAnew(replaced, current))
            {
                lost.AddRange(replaced.Select(ThumbprintOf));
                continue;
            }

            key.Xml = xml.ToString(SaveOptions.DisableFormatting);
            session.Store(key);
            rotated++;
        }

        RefuseLost(lost);
        await session.SaveChangesAsync(cancellationToken);
        if (rotated > 0) LogRotated(rotated);
    }

    // What a certificate encrypted; a key Crawlstone wrote without one is left as it is
    private static IEnumerable<XElement> SecretsOf(XElement key) =>
        key
            .Descendants(Protection + "encryptedSecret")
            .Where(secret => CertificateOf(secret) is not null);

    private static string? CertificateOf(XElement secret) =>
        secret
            .Descendants(Signature + "X509Certificate")
            .FirstOrDefault()?
            .Value;

    private static bool IsOf(XElement secret, X509Certificate2 certificate) =>
        Convert.FromBase64String(CertificateOf(secret)!).AsSpan().SequenceEqual(certificate.RawData);

    private static string ThumbprintOf(XElement secret)
    {
        using var certificate = X509CertificateLoader.LoadCertificate(
            Convert.FromBase64String(CertificateOf(secret)!));

        return certificate.Thumbprint;
    }

    private bool TryEncryptAnew(IReadOnlyList<XElement> secrets, X509Certificate2 current)
    {
        var decryptor = new EncryptedXmlDecryptor(services);
        var encryptor = new CertificateXmlEncryptor(current, loggers);

        try
        {
            foreach (var secret in secrets)
            {
                var plain = decryptor.Decrypt(secret.Elements().Single());
                secret.ReplaceNodes(encryptor.Encrypt(plain).EncryptedElement);
            }

            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private void RefuseLost(IReadOnlyList<string> thumbprints)
    {
        var missing = thumbprints
            .Except(options.Value.LostCertificates, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (missing.Count > 0) throw new InvalidOperationException(MissingMessage(missing, options.Value));
    }

    private static string MissingMessage(IReadOnlyList<string> thumbprints, KeyProtectionOptions options) =>
        $"The database holds keys that another certificate encrypted (SHA-1 {string.Join(", ", thumbprints)}). "
        + $"Put that certificate and its password into {KeyProtectionOptions.Section}:PreviousCertificates:"
        + $"{options.PreviousCertificates.Count} for this start, beside those that are there. Only if it is gone for "
        + $"good, set {KeyProtectionOptions.Section}:LostCertificates:{options.LostCertificates.Count} to that number "
        + "and leave it set: then the secrets it protected have to be entered again";

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "The current certificate has taken over the keys of the one it replaced ({Count})")]
    private partial void LogRotated(int count);
}
