using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// The key that encrypts the Data Protection keys in Postgres, made from the random text of a setting.
/// </summary>
public sealed class EncryptionKey
{
    public const int LeastLength = 32;

    private const string Element = "encryptedKey";

    private const string IdAttribute = "id";

    private static readonly int NonceSize = AesGcm.NonceByteSizes.MaxSize;

    private static readonly int TagSize = AesGcm.TagByteSizes.MaxSize;

    private readonly byte[] _key;

    public EncryptionKey(string text)
    {
        // A file or a form often adds a line break
        var secret = Encoding.UTF8.GetBytes(text.Trim());

        _key = Derive(secret, "Crawlstone.Encryption.Key", 32);
        Id = Convert.ToHexStringLower(Derive(secret, "Crawlstone.Encryption.Id", 8));
    }

    /// <summary>
    /// Tells keys apart without telling anything about them.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// The <see cref="Id"/> of the key that encrypted this, <c>null</c> when it was no such key.
    /// </summary>
    public static string? IdOf(XElement encrypted) =>
        encrypted.Name == Element
            ? (string?)encrypted.Attribute(IdAttribute)
            : null;

    public XElement Encrypt(XElement plain)
    {
        var text = Encoding.UTF8.GetBytes(plain.ToString(SaveOptions.DisableFormatting));
        var sealedText = new byte[NonceSize + text.Length + TagSize];
        var (nonce, ciphertext, tag) = PartsOf(sealedText);

        RandomNumberGenerator.Fill(nonce.Span);
        using var cipher = new AesGcm(_key, TagSize);
        cipher.Encrypt(nonce.Span, text, ciphertext.Span, tag.Span);

        return new XElement(Element, new XAttribute(IdAttribute, Id), Convert.ToBase64String(sealedText));
    }

    /// <summary>
    /// Throws a <see cref="CryptographicException"/> when another key encrypted it or somebody changed it.
    /// </summary>
    public XElement Decrypt(XElement encrypted)
    {
        var sealedText = Convert.FromBase64String(encrypted.Value);
        if (sealedText.Length < NonceSize + TagSize)
            throw new CryptographicException("The encrypted key is cut off");

        var (nonce, ciphertext, tag) = PartsOf(sealedText);
        var text = new byte[ciphertext.Length];

        using var cipher = new AesGcm(_key, TagSize);
        cipher.Decrypt(nonce.Span, ciphertext.Span, tag.Span, text);

        return XElement.Parse(Encoding.UTF8.GetString(text));
    }

    private static (Memory<byte> Nonce, Memory<byte> Ciphertext, Memory<byte> Tag) PartsOf(byte[] sealedText)
    {
        var all = sealedText.AsMemory();

        return (all[..NonceSize], all[NonceSize..^TagSize], all[^TagSize..]);
    }

    // The text is random already, so it needs no slow hash
    private static byte[] Derive(byte[] secret, string purpose, int length) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, length, info: Encoding.UTF8.GetBytes(purpose));
}
