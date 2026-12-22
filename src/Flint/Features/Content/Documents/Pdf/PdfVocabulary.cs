namespace Flint.Features.Content.Documents.Pdf;

// The words of a document, which tell a hyphen at the end of a line that is the word's own from one of the break
public sealed class PdfVocabulary
{
    // Shorter halves, such as `with` and `in`, are words by chance
    private const int MinHalf = 4;

    private readonly HashSet<string> _words = [];

    public PdfVocabulary(IEnumerable<PdfLine> lines)
    {
        var isBroken = false;

        foreach (var line in lines)
        {
            // What follows a break may be half a word
            foreach (var word in line.Words.Skip(isBroken ? 1 : 0))
            {
                _words.Add(PdfText.Plain(word.Text));
            }

            isBroken = line.Text.EndsWith('-');
        }
    }

    /// <summary>Whether the hyphen a line ends with stays between the word there and the next one.</summary>
    public bool KeepsHyphen(string word, string next)
    {
        var start = word[..^1];

        // An address or a word of more than two parts
        if (start.Contains('/') || start.Contains('-') || _words.Contains(PdfText.Plain(word + next))) return true;

        var (first, second) = (PdfText.Plain(start), PdfText.Plain(next));

        return first.Length >= MinHalf
            && second.Length >= MinHalf
            && !_words.Contains(first + second)
            && _words.Contains(first)
            && _words.Contains(second);
    }
}
