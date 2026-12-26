using Tabula;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Reads the lines drawn on a page, without the edges of colored backgrounds.
/// </summary>
public static class PdfRulings
{
    // A filled shape no thicker than this, in points, was meant as a line
    private const double MaxThickness = 3;

    public static List<Ruling> Of(Page page) =>
    [
        .. page.Paths
            .Where(path => !path.IsClipping)
            .SelectMany(LinesOf)
            .Where(line => line.Length > 1)
    ];

    private static IEnumerable<Ruling> LinesOf(PdfPath path)
    {
        if (path.IsStroked) return path.SelectMany(EdgesOf);
        if (!path.IsFilled) return [];

        return path
            .Select(shape => shape.GetBoundingRectangle())
            .OfType<PdfRectangle>()
            .Where(shape => Math.Min(shape.Width, shape.Height) <= MaxThickness)
            .Select(CenterOf);
    }

    private static IEnumerable<Ruling> EdgesOf(PdfSubpath shape)
    {
        if (shape.Commands.Any(command => command is PdfSubpath.BezierCurve)) return [];

        var points = shape.Commands
            .Select(PointOf)
            .OfType<PdfPoint>()
            .ToList();
        if (points.Count > 0 && shape.Commands.Any(command => command is PdfSubpath.Close)) points.Add(points[0]);

        return points
            .Zip(points.Skip(1), LineBetween)
            .OfType<Ruling>();
    }

    private static PdfPoint? PointOf(PdfSubpath.IPathCommand command) =>
        command switch
        {
            PdfSubpath.Move move => move.Location,
            PdfSubpath.Line line => line.To,
            _ => null
        };

    private static Ruling CenterOf(PdfRectangle shape)
    {
        var center = shape.Centroid;

        return shape.Width >= shape.Height
            ? new Ruling(new PdfPoint(shape.Left, center.Y), new PdfPoint(shape.Right, center.Y))
            : new Ruling(new PdfPoint(center.X, shape.Bottom), new PdfPoint(center.X, shape.Top));
    }

    // Tabula takes level and upright lines alone, from the left or the bottom
    private static Ruling? LineBetween(PdfPoint from, PdfPoint to)
    {
        var (left, right) = (Math.Min(from.X, to.X), Math.Max(from.X, to.X));
        var (bottom, top) = (Math.Min(from.Y, to.Y), Math.Max(from.Y, to.Y));
        if (top - bottom < 0.5) return new Ruling(new PdfPoint(left, bottom), new PdfPoint(right, bottom));

        return right - left < 0.5
            ? new Ruling(new PdfPoint(left, bottom), new PdfPoint(left, top))
            : null;
    }
}
