using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

// Each key in Postgres names this class, so it keeps its name and namespace; Data Protection makes it with the services
/// <summary>
/// Decrypts what <c>Encryption:Key</c> or one of the previous keys encrypted.
/// </summary>
public sealed class EncryptionKeyXmlDecryptor(IServiceProvider services) : IXmlDecryptor
{
    private readonly KeyProtectionOptions _options =
        services.GetRequiredService<IOptions<KeyProtectionOptions>>().Value;

    public XElement Decrypt(XElement encryptedElement)
    {
        var id = EncryptionKey.IdOf(encryptedElement);
        var key = _options
            .Keys()
            .FirstOrDefault(key => key.Id == id);

        return key is null
            ? throw new CryptographicException($"The encryption key {id} is not configured")
            : key.Decrypt(encryptedElement);
    }
}
