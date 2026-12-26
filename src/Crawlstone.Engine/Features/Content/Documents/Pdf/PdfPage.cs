namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// The lines of a page in reading order, in regions that read from top to bottom.
/// </summary>
/// <param name="Number">Number of the page.</param>
/// <param name="Regions">Parts of the page in reading order.</param>
public sealed record PdfPage(int Number, IReadOnlyList<PdfRegion> Regions)
{
    /// <summary>
    /// Whether the page is a picture, which nothing can be read from.
    /// </summary>
    public bool IsScanned { get; init; }

    /// <summary>
    /// The lines of all regions, in reading order.
    /// </summary>
    public IEnumerable<PdfLine> Lines => Regions.SelectMany(region => region.Lines);
}
