using UglyToad.PdfPig.Core;

namespace Flint.Features.Content.Documents.Pdf;

// A word where it stands among the others of its angle; `Size` is the size of its font in points
public sealed record PdfWord(string Text, PdfRectangle Bounds, double Baseline, double Size)
{
    public bool IsBold { get; init; }

    // Of a typewriter font, where every character is equally wide
    public bool IsFixed { get; init; }

    public string? Link { get; init; }

    // In degrees; the text of most pages is level
    public double Angle { get; init; }

    // Its middle on the page itself, whatever its angle is
    public PdfPoint Place { get; init; }

    public double Left => Bounds.Left;

    public double Right => Bounds.Right;
}
