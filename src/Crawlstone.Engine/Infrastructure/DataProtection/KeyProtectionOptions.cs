namespace Crawlstone.Engine.Infrastructure.DataProtection;

/// <summary>
/// The certificate that encrypts the Data Protection keys in Postgres, and those a rotation replaced.
/// </summary>
public sealed class KeyProtectionOptions
{
    public const string Section = "Crawlstone:DataProtection";

    /// <summary>
    /// The certificate that encrypts new keys, <c>null</c> for none.
    /// </summary>
    public KeyCertificate? Certificate { get; set; }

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
    /// Whether <see cref="Certificate"/> holds a certificate.
    /// </summary>
    public bool HasCertificate => Certificate is { Pkcs12.Length: > 0 };

    /// <summary>
    /// Each certificate with the name of the setting that holds it.
    /// </summary>
    public IEnumerable<(string Setting, KeyCertificate Certificate)> Certificates()
    {
        if (HasCertificate) yield return ($"{Section}:{nameof(Certificate)}", Certificate!);

        for (var index = 0; index < PreviousCertificates.Count; index++)
        {
            yield return ($"{Section}:{nameof(PreviousCertificates)}:{index}", PreviousCertificates[index]);
        }
    }
}
