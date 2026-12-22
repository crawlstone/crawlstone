namespace Flint.Features.Content.Documents.Pdf;

// The lines of a page in reading order, in regions that read from top to bottom
public sealed record PdfPage(int Number, double Height, IReadOnlyList<PdfRegion> Regions)
{
    // A picture of a page, which nothing can be read from
    public bool IsScanned { get; init; }

    public IEnumerable<PdfLine> Lines => Regions.SelectMany(region => region.Lines);
}
