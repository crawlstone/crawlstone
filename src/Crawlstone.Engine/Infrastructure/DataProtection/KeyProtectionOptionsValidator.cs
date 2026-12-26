using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.DataProtection;

/// <summary>
/// Requires encryption of the key ring outside Development and certificates that open with their keys.
/// </summary>
public sealed class KeyProtectionOptionsValidator : AbstractValidator<KeyProtectionOptions>
{
    private const string Pkcs12Setting =
        $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.Certificate)}:{nameof(KeyCertificate.Pkcs12)}";

    private const string LostSetting =
        $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.LostCertificates)}";

    public KeyProtectionOptionsValidator(IHostEnvironment environment)
    {
        // Development alone may keep the key ring unencrypted
        RuleFor(options => options.HasCertificate)
            .Must(hasCertificate => hasCertificate || environment.IsDevelopment())
            .WithMessage($"{Pkcs12Setting} is not set: outside Development a certificate must encrypt the "
                + "Data Protection keys in Postgres (docs/operations.md has the commands that make one)");

        RuleFor(options => options).Custom(CheckCertificates);

        RuleForEach(options => options.LostCertificates)
            .Must(IsThumbprint)
            .WithMessage($"{LostSetting}:{{CollectionIndex}} must be the SHA-1 number of the certificate, 40 digits "
                + "and letters from A to F, as the failed start names it");
    }

    private static void CheckCertificates(
        KeyProtectionOptions options, ValidationContext<KeyProtectionOptions> context)
    {
        foreach (var (setting, keyCertificate) in options.Certificates())
        {
            if (ProblemOf(keyCertificate) is { } problem) context.AddFailure($"{setting}: {problem}");
        }
    }

    private static string? ProblemOf(KeyCertificate keyCertificate)
    {
        keyCertificate.TryOpen(out var certificate, out var problem);
        certificate?.Dispose();

        return problem;
    }

    private static bool IsThumbprint(string text) => text.Length == 40 && text.All(char.IsAsciiHexDigit);
}
