using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// Encrypts each new key of the ring with <c>Encryption:Key</c>.
/// </summary>
public sealed class EncryptionKeyXmlEncryptor(EncryptionKey key) : IXmlEncryptor
{
    public EncryptedXmlInfo Encrypt(XElement plaintextElement) =>
        new(key.Encrypt(plaintextElement), typeof(EncryptionKeyXmlDecryptor));
}
