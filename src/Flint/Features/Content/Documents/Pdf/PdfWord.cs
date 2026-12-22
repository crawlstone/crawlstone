using UglyToad.PdfPig.Core;

namespace Flint.Features.Content.Documents.Pdf;

// A word where it stands on the page; `Size` is the size of its font in points
public sealed record PdfWord(string Text, PdfRectangle Bounds, double Baseline, double Size)
{
    public bool IsBold { get; init; }

    // Of a typewriter font, where every character is equally wide
    public bool IsFixed { get; init; }

    public string? Link { get; init; }

    public double Left => Bounds.Left;

    public double Right => Bounds.Right;

    public PdfPoint Center => Bounds.Centroid;
}
