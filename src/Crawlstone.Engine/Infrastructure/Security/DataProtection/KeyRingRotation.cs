using System.Security.Cryptography;
using System.Xml.Linq;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

// Every secret of the dashboard hangs on these keys, also on those that expired
/// <summary>
/// Encrypts at start what a replaced key encrypted with the current one, so the old one is needed once.
/// Crawlstone doesn't start without the one it needs, unless that was given up.
/// </summary>
public sealed partial class KeyRingRotation(
    IDocumentStore store, IOptions<KeyProtectionOptions> options, IServiceProvider services,
    ILogger<KeyRingRotation> logger) : IHostedLifecycleService
{
    private static readonly XNamespace Protection = "http://schemas.asp.net/2015/03/dataProtection";

    // Before any service starts: the settings read their secrets that early, and an unreadable ring gets a new key
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        if (options.Value.FindCurrentKey() is { } key) await RotateAsync(key, cancellationToken);
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task RotateAsync(EncryptionKey current, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        var keys = await session.Query<DataProtectionKey>().ToListAsync(cancellationToken);
        var lost = new List<string>();
        var rotated = 0;

        foreach (var key in keys)
        {
            var xml = XElement.Parse(key.Xml);
            var replaced = ListReplaced(xml, current);
            if (replaced.Count == 0) continue;

            if (!TryEncryptAnew(replaced, current))
            {
                lost.AddRange(replaced.Select(secret => EncryptionKey.IdOf(secret)!));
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

    // A key Crawlstone wrote without encryption is left as it is
    private static List<XElement> ListReplaced(XElement key, EncryptionKey current) =>
    [
        .. key
            .Descendants(Protection + "encryptedSecret")
            .Elements()
            .Where(secret => EncryptionKey.IdOf(secret) is { } id && id != current.Id)
    ];

    private bool TryEncryptAnew(IReadOnlyList<XElement> secrets, EncryptionKey current)
    {
        var decryptor = new EncryptionKeyXmlDecryptor(services);

        try
        {
            foreach (var secret in secrets)
            {
                var plain = decryptor.Decrypt(secret);
                secret.ReplaceWith(current.Encrypt(plain));
            }

            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private void RefuseLost(IReadOnlyList<string> ids)
    {
        var missing = ids
            .Except(options.Value.LostKeys, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (missing.Count > 0) throw new InvalidOperationException(MissingMessage(missing, options.Value));
    }

    private static string MissingMessage(IReadOnlyList<string> ids, KeyProtectionOptions options) =>
        $"{KeyProtectionOptions.Section}:Key is not the one that encrypted the secrets in this database (id "
        + $"{string.Join(", ", ids)}). Put the old one back, or to replace it, into {KeyProtectionOptions.Section}:"
        + $"PreviousKeys:{options.PreviousKeys.Count} for this start. Only if it is gone for good, set "
        + $"{KeyProtectionOptions.Section}:LostKeys:{options.LostKeys.Count} to that id and leave it set: then "
        + "the secrets it protected have to be entered again";

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "The current encryption key has taken over the secrets of the one it replaced ({Count})")]
    private partial void LogRotated(int count);
}
