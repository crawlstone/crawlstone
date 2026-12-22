namespace Flint.Features.Content.Documents.Pdf;

// What most of the text looks like, which says what stands out of it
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

        Hyphenated = words
            .Where(word => word.Text.AsSpan().TrimEnd('-').Contains('-'))
            .Select(word => PdfText.Plain(word.Text))
            .ToHashSet();
    }

    // A document in a typewriter font holds prose, not code
    public bool IsFixed { get; }

    // Words with a hyphen of their own, as they stand in the middle of a line
    public IReadOnlySet<string> Hyphenated { get; }

    /// <summary>The level of the heading a line may belong to, or null.</summary>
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
