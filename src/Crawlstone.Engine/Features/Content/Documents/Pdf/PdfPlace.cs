namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// A place in the grid of a table.
/// </summary>
/// <param name="Row">Row, from 0 at the top.</param>
/// <param name="Column">Column, from 0 at the left.</param>
public sealed record PdfPlace(int Row, int Column);
