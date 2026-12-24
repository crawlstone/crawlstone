using UglyToad.PdfPig.Core;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

// A word where it stands among the others of its angle; `Size` is the size of its font in points
public sealed record PdfWord(string Text, PdfRectangle Bounds, double Baseline, double Size)
{
    // In sizes of the font
    private const double MaxKerning = 0.3;

    // Longer ones are a drawing made of letters
    private const int MaxLength = 200;

    public bool IsBold { get; init; }

    // Of a typewriter font, where every character is equally wide
    public bool IsFixed { get; init; }

    // Where its characters begin and end, of which each shows only a part, and how far they are apart
    public double Start { get; init; }

    public double End { get; init; }

    public double Advance { get; init; }

    public string? Link { get; init; }

    // In degrees; the text of most pages is level
    public double Angle { get; init; }

    // Its middle on the page itself, whatever its angle is
    public PdfPoint Place { get; init; }

    public double Left => Bounds.Left;

    public double Right => Bounds.Right;

    /// <summary>Whether the next word is no word of its own: a comma may slip under the letter before it.</summary>
    public bool GoesOnIn(PdfWord next) =>
        Text.Length < MaxLength
        && next.Start < End
        && next.Start > End - MaxKerning * Size
        && Math.Abs(next.Baseline - Baseline) < 0.1
        && Math.Abs(next.Size - Size) < 0.1
        && next.Link == Link;

    public PdfWord JoinedWith(PdfWord next) =>
        this with
        {
            Text = Text + next.Text,
            Bounds = new PdfRectangle(
                Left,
                Math.Min(Bounds.Bottom, next.Bounds.Bottom),
                Math.Max(Right, next.Right),
                Math.Max(Bounds.Top, next.Bounds.Top)),
            End = next.End,
            IsBold = IsBold && next.IsBold,
            IsFixed = IsFixed && next.IsFixed
        };
}
