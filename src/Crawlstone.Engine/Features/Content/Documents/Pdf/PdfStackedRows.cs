namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Splits a ruled row that holds several rows of figures.
/// </summary>
public static class PdfStackedRows
{
    private const string Figures = "0123456789.,$€£%()+-–−* ";

    // A single one may have its spread below it
    private const int MinColumns = 2;

    // In sizes of the font
    private const double MaxShift = 0.4;

    /// <summary>
    /// The rows a ruled row holds, which is itself unless names and figures stand line by line.
    /// </summary>
    public static IEnumerable<IReadOnlyList<IReadOnlyList<PdfLine>>> Of(IReadOnlyList<IReadOnlyList<PdfLine>> row)
    {
        var names = row[0];
        var figures = row
            .Skip(1)
            .Where(cell => cell.Count > 0)
            .ToList();
        var isStacked = names.Count > 1
            && names.Skip(1).All(StartsName)
            && figures.Count >= MinColumns
            && figures.All(cell => cell.Count == names.Count && AreFigures(cell, names));
        if (!isStacked) return [row];

        return Enumerable
            .Range(0, names.Count)
            .Select(line => (IReadOnlyList<IReadOnlyList<PdfLine>>)[.. row.Select(cell => LineOf(cell, line))]);
    }

    private static bool AreFigures(IReadOnlyList<PdfLine> cell, IReadOnlyList<PdfLine> names) =>
        cell
            .Zip(names)
            .All(pair => pair.First.Text.All(Figures.Contains)
                && !IsBracketed(pair.First.Text)
                && Math.Abs(pair.First.Baseline - pair.Second.Baseline) < MaxShift * pair.Second.Size);

    // A name goes on in small letters or in brackets
    private static bool StartsName(PdfLine line) =>
        "$€£".Contains(line.Text[0]) || (char.IsLetterOrDigit(line.Text[0]) && !char.IsLower(line.Text[0]));

    // The spread of the figure above it, or its share; `(800)` alone is a loss of 800
    private static bool IsBracketed(string text) =>
        text.StartsWith('(')
        && text.EndsWith(')')
        && (text.Contains('%') || text.Contains('±') || text.StartsWith("(0.", StringComparison.Ordinal));

    private static IReadOnlyList<PdfLine> LineOf(IReadOnlyList<PdfLine> cell, int line) =>
        cell.Count > 0
            ? [cell[line]]
            : [];
}
