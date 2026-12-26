namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Puts lines together to running text.
/// </summary>
public sealed class PdfParagraph(PdfVocabulary vocabulary)
{
    private readonly List<(string Text, string? Link)> _words = [];

    public bool IsEmpty => _words.Count == 0;

    public int Length => _words.Sum(word => word.Text.Length + 1);

    public bool EndsSentence => _words.Count > 0 && _words[^1].Text[^1] is '.' or '!' or '?' or ':' or ';';

    public void Add(IEnumerable<PdfWord> line)
    {
        var words = line
            .Select(word => (word.Text, word.Link))
            .ToList();
        if (words.Count == 0) return;

        if (_words.Count > 0 && PdfText.Unhyphenated(_words[^1].Text, words[0].Text, vocabulary) is { } start)
        {
            _words[^1] = (start + words[0].Text, _words[^1].Link);
            words.RemoveAt(0);
        }

        _words.AddRange(words);
    }

    public void AddText(string text) => _words.Add((text, null));

    /// <summary>
    /// Writes the words with a space between them, those of one link together, and starts anew.
    /// </summary>
    public void WriteTo(DocumentHtml html)
    {
        for (var index = 0; index < _words.Count;)
        {
            var link = _words[index].Link;
            var run = _words
                .Skip(index)
                .TakeWhile(word => word.Link == link)
                .Select(word => word.Text)
                .ToList();
            var text = string.Join(' ', run);
            if (index > 0) html.Raw(" ");

            _ = link is null
                ? html.Text(text)
                : html.Link(link, text);

            index += run.Count;
        }

        _words.Clear();
    }
}
