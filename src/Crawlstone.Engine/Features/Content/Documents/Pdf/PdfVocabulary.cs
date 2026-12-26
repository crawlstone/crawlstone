namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// The words of a document, which tell whether a hyphen at a line end belongs to the word.
/// </summary>
public sealed class PdfVocabulary
{
    // Shorter parts, such as the `in` of `log-in`, are syllables of too many words
    private const int MinPart = 3;

    private readonly HashSet<string> _words = [];

    // Of the words with a hyphen that stand on one line
    private readonly HashSet<string> _parts = [];

    public PdfVocabulary(IEnumerable<PdfLine> lines)
    {
        var isBroken = false;

        foreach (var line in lines)
        {
            // What follows a break may be half a word
            foreach (var word in line.Words.Skip(isBroken ? 1 : 0))
            {
                Add(PdfText.Plain(word.Text));
            }

            isBroken = line.Text.EndsWith('-');
        }
    }

    /// <summary>
    /// Whether the hyphen a line ends with stays between the word there and the next one.
    /// </summary>
    public bool KeepsHyphen(string word, string next)
    {
        var start = word[..^1];

        if (start.Contains('/') || _words.Contains(PdfText.Plain(word + next))) return true;
        if (_words.Contains(PdfText.Plain(start + next))) return false;

        // `end-to-end`, but `non-appli-` breaks a word
        if (start.Split('-') is [.., _, var last] && _words.Contains(PdfText.Plain(last))) return true;

        // Whoever writes `source-language` writes `source-target` as well
        return IsPart(start.Split('-')[^1]) || IsPart(next.Split('-')[0]);
    }

    private void Add(string word)
    {
        _words.Add(word);

        // One that ends with its hyphen is broken itself
        if (word.Contains('-') && !word.EndsWith('-')) _parts.UnionWith(word.Split('-'));
    }

    private bool IsPart(string half) => PdfText.Plain(half) is { Length: >= MinPart } part && _parts.Contains(part);
}
