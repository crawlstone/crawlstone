using System.Text;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

// The ways a text can stand in a row that nobody encrypted: as it is, or as the bytes of a message or a document
public static class SecretForms
{
    public static IReadOnlyList<string> Of(string secret)
    {
        var bytes = Encoding.UTF8.GetBytes(secret);

        return
        [
            secret,
            Convert.ToHexStringLower(bytes),
            .. Enumerable.Range(0, 3).Select(before => Base64Of(bytes, before))
        ];
    }

    // The part that is the same whatever follows; three bytes make four letters, so what stands before shifts it
    private static string Base64Of(byte[] bytes, int before)
    {
        var letters = Convert.ToBase64String([.. new byte[before], .. bytes]);
        var first = before is 0 ? 0 : before + 1;
        var end = (before + bytes.Length) * 8 / 6;

        return letters[first..end];
    }
}
