namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// A table with ruled cells.
/// </summary>
/// <param name="Top">Upper edge of the table on the page.</param>
/// <param name="Rows">Rows of cells, each cell holding its lines.</param>
public sealed record PdfTable(double Top, IReadOnlyList<IReadOnlyList<IReadOnlyList<PdfLine>>> Rows)
{
    /// <summary>
    /// Angle of its text in degrees.
    /// </summary>
    public double Angle { get; init; }
}
