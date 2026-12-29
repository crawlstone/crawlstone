using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;
using Marten;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

// Every secret of the dashboard hangs on these keys, also on those that expired
/// <summary>
/// Encrypts at start what a replaced key or certificate encrypted with the current one, so the old one is needed once.
/// Crawlstone doesn't start without the one it needs, unless that was given up.
/// </summary>
public sealed partial class KeyRingRotation(
    IDocumentStore store, IOptions<KeyProtectionOptions> options, IServiceProvider services,
    ILoggerFactory loggers, ILogger<KeyRingRotation> logger) : IHostedLifecycleService
{
    private static readonly XNamespace Protection = "http://schemas.asp.net/2015/03/dataProtection";

    // Before any service starts: the settings read their secrets that early, and an unreadable ring gets a new key
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        if (options.Value.FindCurrentKey() is { } key)
        {
            var encryptor = new EncryptionKeyXmlEncryptor(key);
            await RotateAsync(new KeyOwner(key.Id, IsCertificate: false), encryptor, cancellationToken);
            return;
        }

        if (options.Value.FindCurrent() is not { } certificate || !certificate.TryOpen(out var current, out _)) return;

        using (current)
        {
            var encryptor = new CertificateXmlEncryptor(current, loggers);
            await RotateAsync(new KeyOwner(current.Thumbprint, IsCertificate: true), encryptor, cancellationToken);
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task RotateAsync(KeyOwner current, IXmlEncryptor encryptor, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        var keys = await session.Query<DataProtectionKey>().ToListAsync(cancellationToken);
        var lost = new List<KeyOwner>();
        var rotated = 0;

        foreach (var key in keys)
        {
            var xml = XElement.Parse(key.Xml);
            var replaced = ListReplaced(xml, current);
            if (replaced.Count == 0) continue;

            if (!TryEncryptAnew(replaced, encryptor))
            {
                lost.AddRange(replaced.Select(secret => KeyOwner.Of(secret)!));
                continue;
            }

            session.Store(DataProtectionKey.Of(xml, key.Id));
            rotated++;
        }

        RefuseLost(lost);
        await session.SaveChangesAsync(cancellationToken);
        if (rotated > 0) LogRotated(rotated);
    }

    // A key Crawlstone wrote without encryption is left as it is
    private static List<XElement> ListReplaced(XElement key, KeyOwner current) =>
    [
        .. key
            .Descendants(Protection + "encryptedSecret")
            .Where(secret => KeyOwner.Of(secret) is { } owner && owner != current)
    ];

    private bool TryEncryptAnew(IReadOnlyList<XElement> secrets, IXmlEncryptor encryptor)
    {
        try
        {
            foreach (var secret in secrets)
            {
                var plain = DecryptorOf(secret).Decrypt(secret.Elements().Single());
                var encrypted = encryptor.Encrypt(plain);

                secret.ReplaceNodes(encrypted.EncryptedElement);
                secret.SetAttributeValue("decryptorType", encrypted.DecryptorType.AssemblyQualifiedName);
            }

            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private IXmlDecryptor DecryptorOf(XElement secret) =>
        KeyOwner.Of(secret) is { IsCertificate: true }
            ? new EncryptedXmlDecryptor(services)
            : new EncryptionKeyXmlDecryptor(services);

    private void RefuseLost(IReadOnlyList<KeyOwner> owners)
    {
        var missing = owners
            .Distinct()
            .Where(owner => !IsGivenUp(owner))
            .ToList();

        if (missing.Count > 0) throw new InvalidOperationException(MissingMessage(missing));
    }

    private bool IsGivenUp(KeyOwner owner)
    {
        var givenUp = owner.IsCertificate
            ? options.Value.LostCertificates
            : options.Value.LostKeys;

        return givenUp.Contains(owner.Id, StringComparer.OrdinalIgnoreCase);
    }

    private string MissingMessage(IReadOnlyList<KeyOwner> missing)
    {
        var certificates = missing
            .Where(owner => owner.IsCertificate)
            .Select(owner => owner.Id)
            .ToList();

        return certificates.Count > 0
            ? MissingCertificates(certificates)
            : MissingKeys([.. missing.Select(owner => owner.Id)]);
    }

    private string MissingCertificates(IReadOnlyList<string> thumbprints) =>
        $"The database holds keys that another certificate encrypted (SHA-1 {string.Join(", ", thumbprints)}). "
        + $"Put that certificate and its password into {KeyProtectionOptions.Section}:PreviousCertificates:"
        + $"{options.Value.PreviousCertificates.Count} for this start, beside those that are there. Only if it is gone "
        + $"for good, set {KeyProtectionOptions.Section}:LostCertificates:{options.Value.LostCertificates.Count} to "
        + "that number and leave it set: then the secrets it protected have to be entered again";

    private string MissingKeys(IReadOnlyList<string> ids) =>
        $"{KeyProtectionOptions.Section}:Key is not the one that encrypted the secrets in this database (id "
        + $"{string.Join(", ", ids)}). Put the old one back, or to replace it, into {KeyProtectionOptions.Section}:"
        + $"PreviousKeys:{options.Value.PreviousKeys.Count} for this start. Only if it is gone for good, set "
        + $"{KeyProtectionOptions.Section}:LostKeys:{options.Value.LostKeys.Count} to that id and leave it set: then "
        + "the secrets it protected have to be entered again";

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "The current encryption key has taken over the secrets of the one it replaced ({Count})")]
    private partial void LogRotated(int count);
}
