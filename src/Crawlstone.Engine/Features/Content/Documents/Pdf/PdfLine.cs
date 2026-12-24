namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

// Words on one baseline in the order they are read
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

    public IReadOnlyList<PdfWord> Words { get; }

    public string Text { get; }

    public double Left { get; }

    public double Right { get; }

    public double Baseline { get; }

    public double Size { get; }

    public bool IsBold { get; }

    public bool IsFixed { get; }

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
