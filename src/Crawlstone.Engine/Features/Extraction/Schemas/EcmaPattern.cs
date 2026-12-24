using System.Text;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>
/// JSON Schema means JavaScript's patterns. In .NET, `$` also stands before a last line break, and `\d` and `\w` take
/// the digits and letters of every script.
/// </summary>
internal static class EcmaPattern
{
    public static string ToDotNet(string pattern)
    {
        var translated = new StringBuilder(pattern.Length);
        var isInClass = false;
        var isAfterHyphen = false;

        for (var index = 0; index < pattern.Length; index++)
        {
            var character = pattern[index];
            if (character is '\\' && index + 1 < pattern.Length)
            {
                index++;

                // Before a short form it means itself, but before the range that one becomes it would make another
                if (isInClass && isAfterHyphen && pattern[index] is ('d' or 'w'))
                    translated.Insert(translated.Length - 1, '\\');

                isAfterHyphen = false;
                translated.Append(Escaped(pattern[index], isInClass));
                continue;
            }

            isAfterHyphen = character is '-';
            if (character is '[') isInClass = true;
            if (character is ']') isInClass = false;
            translated.Append(character is '$' && !isInClass ? @"\z" : character.ToString());
        }

        return translated.ToString();
    }

    // Inside a class `\D` and `\W` have no short form, and stay as they are
    private static string Escaped(char letter, bool isInClass) =>
        (letter, isInClass) switch
        {
            ('d', true) => "0-9",
            ('d', false) => "[0-9]",
            ('D', false) => "[^0-9]",

            // Ends in a range, so that a `-` behind it still means itself
            ('w', true) => "_a-zA-Z0-9",

            ('w', false) => "[a-zA-Z0-9_]",
            ('W', false) => "[^a-zA-Z0-9_]",
            _ => $@"\{letter}"
        };
}
