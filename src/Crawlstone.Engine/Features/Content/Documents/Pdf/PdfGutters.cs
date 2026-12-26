namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Finds the spaces between narrow columns: no wider than a stretched space, but below each other.
/// </summary>
public static class PdfGutters
{
    // So many lines in a row leave the same place free only between columns
    private const int MinRun = 6;

    // In points; no gutter is narrower
    private const double Step = 3;

    // In sizes of the font
    private const double MinGap = 0.45;

    // A page of more rows is a drawing
    private const int MaxRows = 1_000;

    /// <summary>
    /// The words of each row, by their place in it, that start a new column.
    /// </summary>
    public static IReadOnlySet<(int Row, int Word)> Of(IReadOnlyList<List<PdfWord>> rows)
    {
        var starts = new HashSet<(int, int)>();
        if (rows.Count is < MinRun or > MaxRows) return starts;

        var gaps = rows
            .Select(GapsOf)
            .ToList();
        var right = rows.Max(row => row.Max(word => word.Right));

        for (var x = rows.Min(row => row[0].Left); x < right; x += Step)
        {
            AddRunsAt(x, rows, gaps, starts);
        }

        return starts;
    }

    private static void AddRunsAt(
        double x, IReadOnlyList<List<PdfWord>> rows, List<List<Gap>> gaps, HashSet<(int, int)> starts)
    {
        var run = new List<(int, int)>();

        for (var row = 0; row < rows.Count; row++)
        {
            // Text on one side alone says nothing
            if (x <= rows[row][0].Left || x >= rows[row][^1].Right) continue;

            if (gaps[row].Find(gap => gap.Left < x && gap.Right > x) is { } free)
                run.Add((row, free.Word));
            else
                EndRun();
        }

        EndRun();

        void EndRun()
        {
            if (run.Count >= MinRun) starts.UnionWith(run);
            run.Clear();
        }
    }

    private static List<Gap> GapsOf(List<PdfWord> row)
    {
        var gaps = new List<Gap>();
        var right = row[0].Right;

        for (var index = 1; index < row.Count; index++)
        {
            if (row[index].Left - right > MinGap * row[index].Size) gaps.Add(new Gap(right, row[index].Left, index));
            right = Math.Max(right, row[index].Right);
        }

        return gaps;
    }

    private sealed record Gap(double Left, double Right, int Word);
}
