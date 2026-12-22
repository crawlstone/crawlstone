namespace Flint.Features.Content.Documents.Pdf;

// A column or a run of lines as wide as the page, or a table in their place
public sealed record PdfRegion(IReadOnlyList<PdfLine> Lines)
{
    public PdfTable? Table { get; init; }
}
