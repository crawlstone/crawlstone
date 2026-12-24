namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

// A column or a run of lines as wide as the page, or a table in their place
public sealed record PdfRegion(IReadOnlyList<PdfLine> Lines)
{
    public PdfTable? Table { get; init; }

    // Of the page as this text is read, where the lines get their place from
    public double Height { get; init; }

    // Turned against the text of the page: the names of an axis, a stamp in the margin
    public bool IsAside { get; init; }
}
