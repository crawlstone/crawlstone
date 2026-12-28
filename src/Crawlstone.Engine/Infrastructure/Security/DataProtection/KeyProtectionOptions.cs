namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// The certificate that encrypts the Data Protection keys in Postgres, and those a rotation replaced.
/// </summary>
public sealed class KeyProtectionOptions
{
    public const string Section = "Encryption";

    /// <summary>
    /// The PKCS#12 certificate that encrypts new keys, with its private key and as base64 text, empty for none.
    /// </summary>
    public string Certificate { get; set; } = "";

    /// <summary>
    /// The password of <see cref="Certificate"/>, <c>null</c> for none.
    /// </summary>
    public string? CertificatePassword { get; set; }

    /// <summary>
    /// The certificates a rotation replaced.
    /// At start <see cref="Certificate"/> takes over the keys they encrypted, so each is needed for one start only.
    /// </summary>
    public List<KeyCertificate> PreviousCertificates { get; set; } = [];

    /// <summary>
    /// The SHA-1 thumbprints of certificates that are gone, with every secret their keys protect.
    /// </summary>
    public List<string> LostCertificates { get; set; } = [];

    /// <summary>
    /// <see cref="Certificate"/> with its password, <c>null</c> when none is set.
    /// </summary>
    public KeyCertificate? FindCurrent() =>
        Certificate.Length == 0
            ? null
            : new KeyCertificate
            {
                Pkcs12 = Certificate,
                Password = CertificatePassword
            };

    /// <summary>
    /// Each certificate with the name of the setting that holds it.
    /// </summary>
    public IEnumerable<(string Setting, KeyCertificate Certificate)> Certificates()
    {
        if (FindCurrent() is { } current) yield return ($"{Section}:{nameof(Certificate)}", current);

        for (var index = 0; index < PreviousCertificates.Count; index++)
        {
            yield return ($"{Section}:{nameof(PreviousCertificates)}:{index}", PreviousCertificates[index]);
        }
    }
}
