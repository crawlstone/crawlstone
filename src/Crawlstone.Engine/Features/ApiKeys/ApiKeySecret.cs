using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// A key as a caller sends it: <c>crawlstone_</c>, 256 random bits in 43 characters and a checksum of 6.
/// Only <see cref="Reveal"/> gives the text away, so it can't slip into a log or a JSON body.
/// </summary>
public sealed class ApiKeySecret
{
    /// <summary>
    /// What every key starts with.
    /// </summary>
    public const string Prefix = "crawlstone_";

    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    private const int RandomBytes = 32;

    // The digits 32 bytes need in base 62
    private const int RandomLength = 43;

    // The digits 4 bytes need in base 62
    private const int ChecksumLength = 6;

    private static readonly int Length = Prefix.Length + RandomLength + ChecksumLength;

    private readonly string _text;

    private ApiKeySecret(string text)
    {
        _text = text;
        Hash = Convert.ToHexStringLower(HashOf(text));
    }

    /// <summary>
    /// The SHA-256 hash of the key, the only form that is stored.
    /// </summary>
    // SHA-256 is enough: there is no guessing 256 random bits, so a slow hash would only cost time per request
    public string Hash { get; }

    /// <summary>
    /// The last four characters of the key.
    /// </summary>
    public string LastFour => _text[^4..];

    public static ApiKeySecret Create()
    {
        var random = Encode(RandomNumberGenerator.GetBytes(RandomBytes), RandomLength);
        var body = Prefix + random;

        return new ApiKeySecret(body + ChecksumOf(body));
    }

    /// <summary>
    /// Reads a key, or <c>null</c> for a text that never was one, which its checksum tells without the database.
    /// </summary>
    public static ApiKeySecret? Parse(string text)
    {
        if (text.Length != Length || !text.StartsWith(Prefix, StringComparison.Ordinal)) return null;

        var body = text[..^ChecksumLength];
        var checksum = text[^ChecksumLength..];

        return checksum == ChecksumOf(body)
            ? new ApiKeySecret(text)
            : null;
    }

    // In constant time, so an answer's delay tells nothing about a stored hash
    public bool Matches(string hash) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash), Encoding.ASCII.GetBytes(hash));

    /// <summary>
    /// The key itself, to show it once to whoever made it.
    /// </summary>
    public string Reveal() => _text;

    public override string ToString() => $"{Prefix}…{LastFour}";

    private static string ChecksumOf(string body) => Encode(HashOf(body).AsSpan(..4), ChecksumLength);

    private static byte[] HashOf(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));

    private static string Encode(ReadOnlySpan<byte> bytes, int length)
    {
        var rest = new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
        var digits = new char[length];

        for (var place = length - 1; place >= 0; place--)
        {
            rest = BigInteger.DivRem(rest, Alphabet.Length, out var digit);
            digits[place] = Alphabet[(int)digit];
        }

        return new string(digits);
    }
}
