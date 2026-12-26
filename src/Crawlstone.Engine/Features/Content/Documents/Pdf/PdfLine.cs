namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// The words on one baseline, in the order they are read.
/// </summary>
public sealed class PdfLine
{
    public PdfLine(IEnumerable<PdfWord> words)
    {
        var ordered = words
            .OrderBy(word => word.Left)
            .ToList();

        if (ordered.Count(word => PdfText.IsRightToLeft(word.Text)) * 2 > ordered.Count)
            ordered.Reverse();
        else
            ordered = Joined(ordered);

        Words = ordered;
        Text = string.Join(' ', Words.Select(word => word.Text));
        Left = Words.Min(word => word.Left);
        Right = Words.Max(word => word.Right);
        IsBold = Words.All(word => word.IsBold);
        IsFixed = Words.All(word => word.IsFixed);

        // A raised number or a formula is smaller than the line it stands in
        var main = Words.MaxBy(word => word.Size * word.Text.Length)!;
        Size = main.Size;
        Baseline = main.Baseline;
    }

    /// <summary>
    /// Its words in reading order.
    /// </summary>
    public IReadOnlyList<PdfWord> Words { get; }

    /// <summary>
    /// The words with a space between them.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Left edge.
    /// </summary>
    public double Left { get; }

    /// <summary>
    /// Right edge.
    /// </summary>
    public double Right { get; }

    /// <summary>
    /// Baseline of the word that stands for the line: the one with the most size times length.
    /// </summary>
    public double Baseline { get; }

    /// <summary>
    /// Font size in points of the word that stands for the line, as for <see cref="Baseline"/>.
    /// </summary>
    public double Size { get; }

    /// <summary>
    /// Whether every word is bold.
    /// </summary>
    public bool IsBold { get; }

    /// <summary>
    /// Whether every word is in a typewriter font.
    /// </summary>
    public bool IsFixed { get; }

    /// <summary>
    /// Distance from <see cref="Left"/> to <see cref="Right"/>.
    /// </summary>
    public double Width => Right - Left;

    private static List<PdfWord> Joined(List<PdfWord> words)
    {
        List<PdfWord> joined = [words[0]];

        foreach (var word in words.Skip(1))
        {
            if (joined[^1].GoesOnIn(word))
                joined[^1] = joined[^1].JoinedWith(word);
            else
                joined.Add(word);
        }

        return joined;
    }
}
