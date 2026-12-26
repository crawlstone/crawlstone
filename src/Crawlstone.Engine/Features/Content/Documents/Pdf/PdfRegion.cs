namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// A column, a run of lines as wide as the page, or a table in their place.
/// </summary>
/// <param name="Lines">The lines, empty for a table.</param>
public sealed record PdfRegion(IReadOnlyList<PdfLine> Lines)
{
    /// <summary>
    /// The table, <c>null</c> for a region of lines.
    /// </summary>
    public PdfTable? Table { get; init; }

    /// <summary>
    /// Height of the page as this text is read, from which the lines take their place.
    /// </summary>
    public double Height { get; init; }

    /// <summary>
    /// Whether the text is turned against that of the page, such as the names of an axis or a stamp.
    /// </summary>
    public bool IsAside { get; init; }
}
