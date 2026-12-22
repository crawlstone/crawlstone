using System.Text;
using UglyToad.PdfPig.Content;

namespace Flint.Features.Content.Documents.Pdf;

public static class PdfText
{
    private const char SoftHyphen = '\u00ad';

    /// <summary>The word its letters make in reading order, without ligatures.</summary>
    public static string Of(IReadOnlyList<Letter> letters, PdfAxes axes)
    {
        // Letters stand from left to right on the page, whichever way they are read
        var ordered = letters.OrderBy(letter => axes.Turned(letter.StartBaseLine).X);
        var isReversed = letters.Any(letter => IsRightToLeft(letter.Value));
        var values = isReversed
            ? ordered.Reverse()
            : ordered;

        return Readable(string.Concat(values.Select(letter => letter.Value)));
    }

    public static bool IsRightToLeft(string text) =>
        text.Any(character => character
            is (>= '\u0590' and <= '\u08ff') or (>= '\ufb1d' and <= '\ufdff') or (>= '\ufe70' and < '\ufeff'));

    // Ligatures and the shapes Arabic letters take in a word
    private static string Readable(string text) =>
        text.Any(IsShape)
            ? string.Concat(text.Select(character => IsShape(character) ? Letters(character) : character.ToString()))
            : text;

    /// <summary>
    /// The start of a word that goes on in the next line, without the hyphen of the break, or null for one that ends.
    /// </summary>
    public static string? Unhyphenated(string word, string next, IReadOnlySet<string> hyphenated)
    {
        if (word.EndsWith(SoftHyphen)) return word.TrimEnd(SoftHyphen);
        if (word.Length < 3 || word[^1] is not ('-' or '\u2010') || !char.IsLetterOrDigit(word[^2])) return null;

        // Between numbers or before a name, or written so in the middle of a line, the hyphen is the word's own
        return char.IsLower(next[0]) && !hyphenated.Contains(Plain(word + next))
            ? word[..^1]
            : word;
    }

    /// <summary>A word as it is looked up, without the marks around it.</summary>
    public static string Plain(string word) =>
        word
            .Trim([.. word.Where(character => char.IsPunctuation(character) && character != '-').Distinct()])
            .ToLowerInvariant();

    private static bool IsShape(char character) =>
        character is (>= '\ufb00' and <= '\ufdff') or (>= '\ufe70' and < '\ufeff');

    private static string Letters(char shape) => shape.ToString().Normalize(NormalizationForm.FormKC);
}
