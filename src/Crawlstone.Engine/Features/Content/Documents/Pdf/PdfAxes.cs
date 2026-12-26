using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using PigWord = UglyToad.PdfPig.Content.Word;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// The directions the text of a page runs and stacks in, so text at any angle reads like level text.
/// </summary>
public sealed class PdfAxes
{
    // In degrees; words that differ by less stand on one line
    private const double Step = 5;

    private readonly PdfPoint _along;

    private readonly PdfPoint _origin;

    public PdfAxes(double angle, Page page)
    {
        var radians = angle * Math.PI / 180;

        // Rounded, or the lines of a level page would no longer be level
        _along = new PdfPoint(Math.Round(Math.Cos(radians), 12), Math.Round(Math.Sin(radians), 12));
        _origin = new PdfPoint(0, 0);
        var area = Turned(new PdfRectangle(0, 0, page.Width, page.Height));
        _origin = new PdfPoint(area.Left, area.Bottom);
        (Width, Height) = (area.Width, area.Height);
    }

    public double Width { get; }

    public double Height { get; }

    /// <summary>
    /// The angle a word runs at, in degrees from 0 to below 360.
    /// </summary>
    public static double AngleOf(PigWord word)
    {
        var (start, end) = (word.Letters[0].StartBaseLine, word.Letters[^1].EndBaseLine);

        return word.TextOrientation switch
        {
            TextOrientation.Horizontal => 0,
            TextOrientation.Rotate270 => 90,
            TextOrientation.Rotate180 => 180,
            TextOrientation.Rotate90 => 270,
            _ => (Math.Round(Math.Atan2(end.Y - start.Y, end.X - start.X) * 180 / Math.PI / Step) * Step + 360) % 360
        };
    }

    public PdfPoint Turned(PdfPoint point) =>
        new(
            point.X * _along.X + point.Y * _along.Y - _origin.X,
            point.Y * _along.X - point.X * _along.Y - _origin.Y);

    public PdfRectangle Turned(PdfRectangle area)
    {
        PdfPoint[] corners =
            [Turned(area.BottomLeft), Turned(area.BottomRight), Turned(area.TopLeft), Turned(area.TopRight)];

        return new PdfRectangle(
            corners.Min(corner => corner.X),
            corners.Min(corner => corner.Y),
            corners.Max(corner => corner.X),
            corners.Max(corner => corner.Y));
    }
}
