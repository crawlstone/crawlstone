namespace Flint.Infrastructure.DataProtection;

// The certificate that encrypts the Data Protection keys in Postgres, and those a rotation replaced
public sealed class KeyProtectionOptions
{
    public const string Section = "Flint:DataProtection";

    public KeyCertificate? Certificate { get; set; }

    // They decrypt the keys they encrypted, until those keys expire; new keys go to Certificate alone
    public List<KeyCertificate> PreviousCertificates { get; set; } = [];

    public bool HasCertificate => Certificate is { Pkcs12.Length: > 0 };

    // Each certificate under the setting that names it
    public IEnumerable<(string Setting, KeyCertificate Certificate)> Certificates()
    {
        if (HasCertificate) yield return ($"{Section}:{nameof(Certificate)}", Certificate!);

        for (var index = 0; index < PreviousCertificates.Count; index++)
        {
            yield return ($"{Section}:{nameof(PreviousCertificates)}:{index}", PreviousCertificates[index]);
        }
    }
}
