namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Puts words that stand on one baseline and close together on a line.
/// </summary>
public static class PdfLines
{
    // A raised or lowered character is this far from its line, in sizes of the larger font
    private const double MaxShift = 0.4;

    // Two columns are further apart than this, in sizes of the font; a line it cuts all the same is put together again
    private const double MaxGap = 1;

    public static IReadOnlyList<PdfLine> Of(IEnumerable<PdfWord> words)
    {
        var rows = new List<List<PdfWord>>();

        foreach (var word in words.OrderByDescending(word => word.Baseline).ThenBy(word => word.Left))
        {
            if (rows.Count > 0 && IsOnRow(word, rows[^1]))
                rows[^1].Add(word);
            else
                rows.Add([word]);
        }

        var ordered = rows
            .Select(row => row.OrderBy(word => word.Left).ToList())
            .ToList();
        var starts = PdfGutters.Of(ordered);

        return [.. ordered.SelectMany((row, index) => Split(row, word => starts.Contains((index, word))))];
    }

    /// <summary>
    /// The lines of one baseline put together, such as the cells of a table without rules.
    /// </summary>
    public static IReadOnlyList<PdfLine> Joined(IEnumerable<PdfLine> lines)
    {
        var rows = new List<List<PdfWord>>();

        foreach (var line in lines.OrderByDescending(line => line.Baseline))
        {
            if (rows.Count > 0 && IsOnRow(line.Words[0], rows[^1]))
                rows[^1].AddRange(line.Words);
            else
                rows.Add([.. line.Words]);
        }

        return [.. rows.Select(row => new PdfLine(row))];
    }

    private static bool IsOnRow(PdfWord word, List<PdfWord> row) =>
        row[0].Baseline - word.Baseline <= MaxShift * Math.Max(word.Size, row[0].Size);

    private static IEnumerable<PdfLine> Split(List<PdfWord> row, Func<int, bool> startsColumn)
    {
        var (start, right) = (0, row[0].Right);

        for (var index = 1; index < row.Count; index++)
        {
            var word = row[index];

            if (startsColumn(index) || word.Left - right > MaxGap * word.Size)
            {
                yield return new PdfLine(row[start..index]);
                start = index;
            }

            right = Math.Max(right, word.Right);
        }

        yield return new PdfLine(row[start..]);
    }
}
