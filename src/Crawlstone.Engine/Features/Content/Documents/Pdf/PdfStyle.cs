namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// What most of the text of a document looks like, which tells what stands out of it.
/// </summary>
public sealed class PdfStyle
{
    private const double First = 1.6;

    private const double Second = 1.3;

    private const double Third = 1.15;

    // A longer bold line is a sentence
    private const int MaxBoldLength = 100;

    private readonly double _size;

    private readonly bool _isBold;

    public PdfStyle(IReadOnlyList<PdfPage> pages)
    {
        var words = pages
            .SelectMany(page => page.Lines)
            .SelectMany(line => line.Words)
            .ToList();

        _size = words
            .GroupBy(word => Math.Round(word.Size * 2) / 2)
            .MaxBy(sizes => sizes.Sum(word => word.Text.Length))?.Key ?? 0;
        _isBold = MostAre(words, word => word.IsBold);
        IsFixed = MostAre(words, word => word.IsFixed);
        Vocabulary = new PdfVocabulary(pages.SelectMany(page => page.Lines));
    }

    /// <summary>
    /// Whether most text is in a typewriter font, which then holds prose and not code.
    /// </summary>
    public bool IsFixed { get; }

    public PdfVocabulary Vocabulary { get; }

    /// <summary>
    /// The level of the heading a line may belong to, or null.
    /// </summary>
    public int? HeadingLevelOf(PdfLine line)
    {
        if (!line.Text.Any(char.IsLetter)) return null;

        return (line.Size / _size) switch
        {
            >= First => 1,
            >= Second => 2,
            >= Third => 3,
            >= 0.95 when line.IsBold && !_isBold && line.Text.Length <= MaxBoldLength => 3,
            _ => null
        };
    }

    private static bool MostAre(List<PdfWord> words, Func<PdfWord, bool> isOne) =>
        words.Where(isOne).Sum(word => word.Text.Length) * 2 > words.Sum(word => word.Text.Length);
}
