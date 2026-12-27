using System.Security.Cryptography;
using System.Text;

namespace Crawlstone.Accounts.SecondFactor;

/// <summary>
/// Codes that stand in for a lost authenticator app, each of them once.
/// </summary>
public static class RecoveryCodes
{
    private const int Count = 8;

    private const int Length = 10;

    // Without the letters and digits that look alike
    private const string Letters = "abcdefghjkmnpqrstuvwxyz23456789";

    public static IReadOnlyList<string> Create() =>
        [.. Enumerable.Range(0, Count).Select(_ => RandomNumberGenerator.GetString(Letters, Length))];

    // A fast hash will do: nobody guesses 49 random bits
    public static string HashOf(string code)
    {
        var letters = code.Where(char.IsAsciiLetterOrDigit);
        var plain = string.Concat(letters).ToLowerInvariant();

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plain)));
    }
}
