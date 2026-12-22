using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;

namespace Flint.Features.Content.Documents.Pdf;

// The directions text runs and stacks in, so a page whose text stands upright is read like any other
public sealed class PdfAxes
{
    private readonly PdfPoint _along;

    private readonly PdfPoint _origin;

    public PdfAxes(TextOrientation orientation, Page page)
    {
        Orientation = orientation;
        _along = orientation switch
        {
            TextOrientation.Rotate90 => new PdfPoint(0, -1),
            TextOrientation.Rotate180 => new PdfPoint(-1, 0),
            TextOrientation.Rotate270 => new PdfPoint(0, 1),
            _ => new PdfPoint(1, 0)
        };

        _origin = new PdfPoint(0, 0);
        var area = Turned(new PdfRectangle(0, 0, page.Width, page.Height));
        _origin = new PdfPoint(area.Left, area.Bottom);
        (Width, Height) = (area.Width, area.Height);
    }

    public TextOrientation Orientation { get; }

    public double Width { get; }

    public double Height { get; }

    public PdfPoint Turned(PdfPoint point) =>
        new(
            point.X * _along.X + point.Y * _along.Y - _origin.X,
            point.Y * _along.X - point.X * _along.Y - _origin.Y);

    public PdfRectangle Turned(PdfRectangle area)
    {
        var (one, other) = (Turned(area.BottomLeft), Turned(area.TopRight));

        return new PdfRectangle(
            Math.Min(one.X, other.X), Math.Min(one.Y, other.Y), Math.Max(one.X, other.X), Math.Max(one.Y, other.Y));
    }
}
