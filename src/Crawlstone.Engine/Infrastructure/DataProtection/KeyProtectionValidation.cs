using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.DataProtection;

// Outside Development the key ring is encrypted, and every configured certificate opens with its private key
public sealed class KeyProtectionValidation(IHostEnvironment environment) : IValidateOptions<KeyProtectionOptions>
{
    private const string Pkcs12Setting =
        $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.Certificate)}:{nameof(KeyCertificate.Pkcs12)}";

    public ValidateOptionsResult Validate(string? name, KeyProtectionOptions options)
    {
        var failures = FailuresOf(options).ToList();

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private IEnumerable<string> FailuresOf(KeyProtectionOptions options)
    {
        if (IsMissingItsCertificate(options))
        {
            yield return $"{Pkcs12Setting} is not set: outside Development a certificate must encrypt the "
                + "Data Protection keys in Postgres (docs/operations.md has the commands that make one)";
        }

        foreach (var (setting, keyCertificate) in options.Certificates())
        {
            var opens = keyCertificate.TryOpen(out var certificate, out var problem);
            certificate?.Dispose();

            if (opens) continue;

            yield return $"{setting}: {problem}";
        }

        for (var index = 0; index < options.LostCertificates.Count; index++)
        {
            if (IsThumbprint(options.LostCertificates[index])) continue;

            yield return $"{KeyProtectionOptions.Section}:{nameof(options.LostCertificates)}:{index} must be the SHA-1 "
                + "number of the certificate, 40 digits and letters from A to F, as the failed start names it";
        }
    }

    private static bool IsThumbprint(string text) => text.Length == 40 && text.All(char.IsAsciiHexDigit);

    // Development alone may keep the key ring unencrypted
    private bool IsMissingItsCertificate(KeyProtectionOptions options) =>
        !options.HasCertificate && !environment.IsDevelopment();
}
