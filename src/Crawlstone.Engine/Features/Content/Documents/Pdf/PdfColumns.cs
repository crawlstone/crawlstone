namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Cuts a page at the gutters between its columns, and above and below what runs across them.
/// </summary>
public static class PdfColumns
{
    // A gutter has lines on both sides of it
    private const int MinLines = 3;

    // Narrower ones are the columns of a table, which reads row by row
    private const double MinWidth = 0.15;

    // Wider than this part of the page is no column
    private const double MaxColumn = 0.55;

    // Text fills its column, the cells of a table seldom do
    private const double MinFill = 0.6;

    // A cell seldom holds so many words, a line of text does
    private const int MinWords = 6;

    // A page of more pieces is a drawing, for which no order is right
    private const int MaxLines = 2_000;

    public static IReadOnlyList<IReadOnlyList<PdfLine>> Of(IReadOnlyList<PdfLine> lines, double pageWidth)
    {
        if (lines.Count == 0) return [];

        var ordered = lines
            .OrderByDescending(line => line.Baseline)
            .ToList();
        if (ordered.Count > MaxLines) return [ordered];

        var regions = new List<IReadOnlyList<PdfLine>>();
        Cut(ordered, MinWidth * pageWidth, regions);
        return regions;
    }

    private static void Cut(List<PdfLine> lines, double minWidth, List<IReadOnlyList<PdfLine>> regions)
    {
        if (TryGutter(lines, minWidth) is { } gutter)
        {
            Cut([.. lines.Where(line => line.Right <= gutter)], minWidth, regions);
            Cut([.. lines.Where(line => line.Right > gutter)], minWidth, regions);
        }
        else if (LongestInColumns(lines, minWidth) is { } inColumns)
        {
            var (start, end) = (inColumns.Start.Value, inColumns.End.Value);
            if (start > 0) Cut(lines[..start], minWidth, regions);
            Cut(lines[inColumns], minWidth, regions);
            if (end < lines.Count) Cut(lines[end..], minWidth, regions);
        }
        else
        {
            regions.Add(lines);
        }
    }

    // A title above two columns is as wide as both, or short and in their middle
    private static Range? LongestInColumns(List<PdfLine> lines, double minWidth)
    {
        var (left, right) = (lines.Min(line => line.Left), lines.Max(line => line.Right));
        var middle = (left + right) / 2;

        return Longest(lines, minWidth, line => line.Width > MaxColumn * (right - left))
            ?? Longest(lines, minWidth, line => line.Left < middle && line.Right > middle);
    }

    // The most lines in columns between two that run across them
    private static Range? Longest(List<PdfLine> lines, double minWidth, Func<PdfLine, bool> isAcross)
    {
        var (start, length) = (0, 0);
        var longest = default(Range?);

        for (var index = 0; index <= lines.Count; index++)
        {
            if (index < lines.Count && !isAcross(lines[index])) continue;

            var range = start..index;
            var isLonger = index - start > length && index - start < lines.Count;
            if (isLonger && TryGutter(lines[range], minWidth) is not null) (longest, length) = (range, index - start);

            start = index + 1;
        }

        return longest;
    }

    // The widest strip no line reaches into that has text columns on both sides
    private static double? TryGutter(List<PdfLine> lines, double minWidth)
    {
        if (lines.Count < 2 * MinLines) return null;

        var fromLeft = lines
            .OrderBy(line => line.Left)
            .ToList();
        var (widest, gutter) = (0d, default(double?));
        var right = fromLeft[0].Right;

        for (var index = 1; index < fromLeft.Count; index++)
        {
            var gap = fromLeft[index].Left - right;

            if (gap > widest && AreColumns(fromLeft[..index], fromLeft[index..], minWidth))
                (widest, gutter) = (gap, right);

            right = Math.Max(right, fromLeft[index].Right);
        }

        return gutter;
    }

    // A column may hold a table in place of text, then it is as wide as the other one, or as two or three of it
    private static bool AreColumns(List<PdfLine> left, List<PdfLine> right, double minWidth)
    {
        if (left.Count < MinLines || right.Count < MinLines) return false;

        var (leftWidth, rightWidth) = (WidthOf(left), WidthOf(right));
        if (leftWidth < minWidth || rightWidth < minWidth) return false;

        if (IsText(left, minWidth) && IsText(right, minWidth)) return true;

        var ratio = Math.Max(leftWidth, rightWidth) / Math.Min(leftWidth, rightWidth);
        return Math.Abs(ratio - Math.Round(ratio)) < 0.1 && ratio < 3.5 && HoldsText(left) && HoldsText(right);
    }

    private static bool HoldsText(List<PdfLine> lines) =>
        lines.Count(line => line.Words.Count >= MinWords) >= MinLines;

    private static double WidthOf(List<PdfLine> lines) =>
        lines.Max(line => line.Right) - lines.Min(line => line.Left);

    // Most lines are about as long as the long ones, which are not always those that fill the side: it may hold columns
    private static bool IsText(List<PdfLine> lines, double minWidth)
    {
        var widths = lines
            .Select(line => line.Width)
            .Order()
            .ToList();
        var usual = widths[widths.Count * 9 / 10];

        return usual >= minWidth && widths[widths.Count / 2] >= MinFill * usual;
    }
}
