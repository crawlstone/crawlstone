using System.Globalization;
using System.Text;

namespace Crawlstone.Engine.Map.Relevance;

// A text as a search compares it: words alone, without case, accents and what stands between them
internal sealed class SearchText
{
    private static readonly SearchText Empty = new(" ");

    // With a space at both ends, so that a phrase is found between whole words only
    private readonly string _text;

    private SearchText(string text) => _text = text;

    public bool IsEmpty => _text.Length <= 1;

    public IEnumerable<string> Words => _text.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    public static SearchText Of(string? text)
    {
        if (string.IsNullOrEmpty(text)) return Empty;

        var result = new StringBuilder(" ", text.Length + 2);

        foreach (var rune in Decomposed(text).EnumerateRunes())
        {
            // An accent of the letter before
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark) continue;

            if (Rune.IsLetterOrDigit(rune)) result.Append(Rune.ToLowerInvariant(rune));
            else if (result[^1] != ' ') result.Append(' ');
        }

        if (result[^1] != ' ') result.Append(' ');

        return new SearchText(result.ToString());
    }

    public bool HasPhrase(SearchText phrase) => _text.Contains(phrase._text, StringComparison.Ordinal);

    // Also within a longer word, as in `Holz` and `Zirbenholz`
    public bool Has(string word) => _text.Contains(word, StringComparison.Ordinal);

    // Half a character, as a title can hold, has no decomposed form and becomes a mark of its own first;
    // neither has U+FFFE, which is no character at all
    private static string Decomposed(string text) =>
        Ascii.IsValid(text)
            ? text
            : string.Concat(text.EnumerateRunes()).Replace('\uFFFE', ' ').Normalize(NormalizationForm.FormD);
}
