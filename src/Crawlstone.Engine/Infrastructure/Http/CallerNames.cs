using System.Buffers;

namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// Names a caller made up, as much of them as may be told or stored. A whole header line in the place of a name brings
/// its secret along, so a name ends with the first character that no header's name can hold.
/// </summary>
internal static class CallerNames
{
    private const int MaxLength = 50;

    // A token of RFC 9110
    private static readonly SearchValues<char> Characters =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ");

    /// <summary>What of the name may be told, and nothing that says whether there was more.</summary>
    public static string Quoted(string name)
    {
        var end = name.AsSpan().IndexOfAnyExcept(Characters);
        var quoted = end < 0 ? name : name[..end];

        return quoted[..Math.Min(quoted.Length, MaxLength)];
    }

    /// <summary>The same with a sign where the name was cut.</summary>
    public static string Told(string name)
    {
        var quoted = Quoted(name);

        return quoted.Length == name.Length
            ? name
            : $"{quoted}…";
    }

    /// <summary>Whether a header can have the name.</summary>
    public static bool IsOfHeader(string name) => name.Length > 0 && !name.AsSpan().ContainsAnyExcept(Characters);
}
