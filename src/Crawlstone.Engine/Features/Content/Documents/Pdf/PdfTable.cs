namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

// A table with ruled cells, row by row; each cell holds its lines
public sealed record PdfTable(double Top, IReadOnlyList<IReadOnlyList<IReadOnlyList<PdfLine>>> Rows)
{
    // In degrees, as its words are turned
    public double Angle { get; init; }
}
