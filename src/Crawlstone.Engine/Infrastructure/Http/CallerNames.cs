using System.Buffers;

namespace Crawlstone.Engine.Infrastructure.Http;

// A made-up name ends at the first character no header name holds, so a pasted header line leaks no secret
internal static class CallerNames
{
    private const int MaxLength = 50;

    // A token of RFC 9110
    private static readonly SearchValues<char> Characters =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ");

    // What of the name may be told, and nothing that says whether there was more
    public static string Quoted(string name)
    {
        var end = name.AsSpan().IndexOfAnyExcept(Characters);
        var quoted = end < 0 ? name : name[..end];

        return quoted[..Math.Min(quoted.Length, MaxLength)];
    }

    // The same with a sign where the name was cut
    public static string Told(string name)
    {
        var quoted = Quoted(name);

        return quoted.Length == name.Length
            ? name
            : $"{quoted}…";
    }

    // Whether a header can have the name
    public static bool IsOfHeader(string name) => name.Length > 0 && !name.AsSpan().ContainsAnyExcept(Characters);
}
