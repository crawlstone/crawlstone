using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Crawlstone.Accounts.SecondFactor;

/// <summary>
/// The key an authenticator app shares with Crawlstone, and the six digits it makes every 30 seconds (RFC 6238).
/// </summary>
public sealed class AuthenticatorKey(byte[] bytes)
{
    private const int StepSeconds = 30;

    private const string Base32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>
    /// The key as a person types it into the app.
    /// </summary>
    public string Text { get; } = Encode(bytes);

    // 160 bits, which RFC 4226 recommends and every app takes
    public static AuthenticatorKey Create() => new(RandomNumberGenerator.GetBytes(20));

    public byte[] ToArray() => [.. bytes];

    /// <summary>
    /// The address the app reads from a QR code.
    /// </summary>
    public string AddressFor(string account) =>
        $"otpauth://totp/Crawlstone:{Uri.EscapeDataString(account)}?secret={Text}&issuer=Crawlstone";

    /// <summary>
    /// The time step whose code this is, <c>null</c> for none; a clock may be one step off.
    /// </summary>
    public long? StepOf(string code, DateTimeOffset now)
    {
        var current = now.ToUnixTimeSeconds() / StepSeconds;
        var given = Encoding.UTF8.GetBytes(code);

        foreach (var step in (long[])[current, current - 1, current + 1])
        {
            var expected = Encoding.UTF8.GetBytes(CodeAt(step));
            if (CryptographicOperations.FixedTimeEquals(expected, given)) return step;
        }

        return null;
    }

    public string CodeAt(DateTimeOffset time) => CodeAt(time.ToUnixTimeSeconds() / StepSeconds);

    // The last four bits of the hash say where in it the number begins
    private string CodeAt(long step)
    {
        var counter = new byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);

        var hash = HMACSHA1.HashData(bytes, counter);
        var offset = hash[^1] & 0x0F;
        var number = BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(offset)) & 0x7FFF_FFFF;

        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    // Five bits a letter; the 20 bytes leave no rest to pad
    private static string Encode(byte[] bytes)
    {
        var bits = string.Concat(bytes.Select(value => value.ToString("b8", CultureInfo.InvariantCulture)));
        var letters = bits
            .Chunk(5)
            .Select(chunk => Base32[Convert.ToInt32(new string(chunk), 2)]);

        return string.Concat(letters);
    }
}
