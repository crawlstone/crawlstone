using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

/// <summary>
/// Keeps the plain words and short numbers of an error message and masks the rest: whatever stands in quotes, and
/// each address, host, path, key or id. So what nobody thought of is masked too.
/// </summary>
public static partial class MaskedText
{
    public const string Mask = "[…]";

    private const int MaxLength = 300;

    private static readonly char[] Punctuation = ['.', ',', ';', ':', '!', '?', '(', ')', '[', ']'];

    /// <summary>
    /// The first line alone, since what follows often is the input or a whole query.
    /// </summary>
    public static string Of(string text)
    {
        var line = text.Trim().Split('\n', '\r')[0];
        var unquoted = Quoted().Replace(line, $" {Mask} ");

        var words = RepeatedKey()
            .Replace(unquoted, Mask)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(MaskWord);

        var masked = Repeated().Replace(string.Join(' ', words), Mask);
        return masked.Length <= MaxLength ? masked : $"{masked[..MaxLength]}…";
    }

    private static string MaskWord(string word)
    {
        var core = word.Trim(Punctuation);
        if (core is "" or "…" || Word().IsMatch(core) || Number().IsMatch(core)) return word;

        var start = word.IndexOf(core, StringComparison.Ordinal);
        return $"{word[..start]}{Mask}{word[(start + core.Length)..]}";
    }

    // From the first quote to the last, since the text between may hold quotes itself. The one in "can't" is none
    [GeneratedRegex("""(?<![A-Za-z])['"`‘“«].*['"`’”»](?![A-Za-z])|(?<![A-Za-z])['"`‘“«].*""")]
    private static partial Regex Quoted();

    // .NET names the key that a dictionary has twice without quotes
    [GeneratedRegex(@"(?<=\bKey: ).*")]
    private static partial Regex RepeatedKey();

    // A word, or a name such as PartialChain
    [GeneratedRegex(@"^(?:[A-Za-z]?[a-z]{0,20}(?:['’-][a-z]{1,20})*|[A-Z]{2,8}|(?:[A-Z][a-z]{1,15}){2,4})\z")]
    private static partial Regex Word();

    // Short ones, or a code of Postgres such as 42P01
    [GeneratedRegex(@"^(?:[0-9]{1,6}|[0-9][0-9A-Z]{4})\z")]
    private static partial Regex Number();

    [GeneratedRegex("""\[…\](?: \[…\])+""")]
    private static partial Regex Repeated();
}
