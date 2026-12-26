using UglyToad.PdfPig.Core;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// A word where it stands among the others of its angle.
/// </summary>
/// <param name="Text">The characters.</param>
/// <param name="Bounds">Box around the word.</param>
/// <param name="Baseline">Height of the line the word stands on.</param>
/// <param name="Size">Size of its font in points.</param>
public sealed record PdfWord(string Text, PdfRectangle Bounds, double Baseline, double Size)
{
    // In sizes of the font
    private const double MaxKerning = 0.3;

    // Longer ones are a drawing made of letters
    private const int MaxLength = 200;

    /// <summary>
    /// Whether the font is bold.
    /// </summary>
    public bool IsBold { get; init; }

    /// <summary>
    /// Whether the font is a typewriter one, where every character is equally wide.
    /// </summary>
    public bool IsFixed { get; init; }

    /// <summary>
    /// Where its first character begins.
    /// </summary>
    public double Start { get; init; }

    /// <summary>
    /// Where its last character ends.
    /// </summary>
    public double End { get; init; }

    /// <summary>
    /// Distance from one character to the next.
    /// </summary>
    public double Advance { get; init; }

    /// <summary>
    /// Address the word links to, <c>null</c> when it is no link.
    /// </summary>
    public string? Link { get; init; }

    /// <summary>
    /// Angle of its text in degrees, 0 for level text.
    /// </summary>
    public double Angle { get; init; }

    /// <summary>
    /// Its middle on the page itself, whatever its angle.
    /// </summary>
    public PdfPoint Place { get; init; }

    /// <summary>
    /// Left edge.
    /// </summary>
    public double Left => Bounds.Left;

    /// <summary>
    /// Right edge.
    /// </summary>
    public double Right => Bounds.Right;

    /// <summary>
    /// Whether the next word is no word of its own: a comma may slip under the letter before it.
    /// </summary>
    public bool GoesOnIn(PdfWord next) =>
        Text.Length < MaxLength
        && next.Start < End
        && next.Start > End - MaxKerning * Size
        && Math.Abs(next.Baseline - Baseline) < 0.1
        && Math.Abs(next.Size - Size) < 0.1
        && next.Link == Link;

    /// <summary>
    /// The two words as one.
    /// </summary>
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
