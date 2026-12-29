using System.Xml.Linq;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// One key of the Data Protection key ring, as stored in Postgres.
/// </summary>
public sealed class DataProtectionKey
{
    /// <summary>
    /// The name Data Protection gave the key.
    /// </summary>
    public string Id { get; set; } = "";

    /// <summary>
    /// The XML of the key, as Data Protection wrote it.
    /// </summary>
    public string Xml { get; set; } = "";

    /// <summary>
    /// The stored form of a key.
    /// </summary>
    public static DataProtectionKey Of(XElement element, string friendlyName)
    {
        var stored = new XElement(element);
        NameDecryptorAlone(stored);

        return new DataProtectionKey
        {
            Id = friendlyName,
            Xml = stored.ToString(SaveOptions.DisableFormatting)
        };
    }

    // With its assembly's version, an older Crawlstone couldn't load the class after a step back
    private static void NameDecryptorAlone(XElement key)
    {
        var decryptor = typeof(EncryptionKeyXmlDecryptor);
        var names = key
            .Descendants()
            .Attributes("decryptorType")
            .Where(name => name.Value == decryptor.AssemblyQualifiedName);

        foreach (var name in names)
        {
            name.Value = DecryptorName;
        }
    }

    /// <summary>
    /// How a stored key names <see cref="EncryptionKeyXmlDecryptor"/>.
    /// </summary>
    public static string DecryptorName { get; } =
        $"{typeof(EncryptionKeyXmlDecryptor).FullName}, {typeof(EncryptionKeyXmlDecryptor).Assembly.GetName().Name}";
}
