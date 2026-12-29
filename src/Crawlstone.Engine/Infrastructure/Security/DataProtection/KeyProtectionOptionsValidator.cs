using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// Requires encryption of the key ring outside Development, keys long enough and certificates that open.
/// </summary>
public sealed class KeyProtectionOptionsValidator : AbstractValidator<KeyProtectionOptions>
{
    private const string KeySetting = $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.Key)}";

    private const string PreviousSetting =
        $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.PreviousKeys)}";

    private const string LostKeysSetting = $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.LostKeys)}";

    private const string LostSetting =
        $"{KeyProtectionOptions.Section}:{nameof(KeyProtectionOptions.LostCertificates)}";

    public KeyProtectionOptionsValidator(IHostEnvironment environment)
    {
        // Development alone may keep the key ring unencrypted
        RuleFor(options => options.Key)
            .NotEmpty()
            .When(options => options.Certificate.Length == 0 && !environment.IsDevelopment())
            .WithMessage($"{KeySetting} is not set. Take a random text, such as one from `openssl rand -hex 32`, and "
                + "keep a copy: nobody can read the stored secrets without it");

        RuleFor(options => options.Key)
            .Must(IsLongEnough)
            .When(options => options.Key.Length > 0)
            .WithMessage($"{KeySetting} must be a random text of at least {EncryptionKey.LeastLength} characters, "
                + "such as one from `openssl rand -hex 32`");

        RuleForEach(options => options.PreviousKeys)
            .Must(IsLongEnough)
            .WithMessage($"{PreviousSetting}:{{CollectionIndex}} must be the text that {KeySetting} held before, "
                + $"of at least {EncryptionKey.LeastLength} characters");

        RuleForEach(options => options.LostKeys)
            .Must(IsKeyId)
            .WithMessage($"{LostKeysSetting}:{{CollectionIndex}} must be the id of the key, 16 digits and letters "
                + "from a to f, as the failed start names it");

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

    private static bool IsLongEnough(string text) => text.Trim().Length >= EncryptionKey.LeastLength;

    private static bool IsKeyId(string text) => text.Length == 16 && text.All(char.IsAsciiHexDigit);

    private static bool IsThumbprint(string text) => text.Length == 40 && text.All(char.IsAsciiHexDigit);
}
