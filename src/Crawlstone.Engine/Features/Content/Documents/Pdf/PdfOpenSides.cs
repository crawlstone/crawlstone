using Tabula;
using UglyToad.PdfPig.Core;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

// The rules a table leaves out at its left and right, where its first and last column stand between level rules alone
public static class PdfOpenSides
{
    // Rules this close, in points, meet
    private const double Tolerance = 2;

    // In points, less is a rule drawn over the edge
    private const double MinColumn = 12;

    // So many level rules end below each other only where a column does
    private const int MinRules = 4;

    /// <summary>The upright rules that close a table, none when it is closed already.</summary>
    public static IEnumerable<Ruling> Of(PdfRectangle table, IReadOnlyList<Ruling> rulings)
    {
        var level = rulings
            .Where(rule => rule.IsHorizontal && IsWithin(rule.Y1, table.Bottom, table.Top))
            .ToList();
        var upright = rulings
            .Where(rule => rule.IsVertical && IsWithin(rule.X1, table.Left, table.Right))
            .Where(rule => rule.Bottom < table.Top && rule.Top > table.Bottom)
            .ToList();
        if (upright.Count == 0) return [];

        // The head may begin above the first column that is closed
        var (bottom, top) = (upright.Min(LowerEnd), upright.Max(UpperEnd));
        var left = level
            .Where(rule => rule.X1 < table.Left - MinColumn && rule.X2 > table.Left - Tolerance)
            .Select(rule => rule.X1);
        var right = level
            .Where(rule => rule.X2 > table.Right + MinColumn && rule.X1 < table.Right + Tolerance)
            .Select(rule => rule.X2);

        return new[] { SharedEnd(left), SharedEnd(right) }
            .OfType<double>()
            .Select(side => new Ruling(new PdfPoint(side, bottom), new PdfPoint(side, top)));
    }

    private static double? SharedEnd(IEnumerable<double> ends) =>
        ends
            .GroupBy(end => Math.Round(end / Tolerance))
            .Where(shared => shared.Count() >= MinRules)
            .MaxBy(shared => shared.Count())
            ?.First();

    private static double LowerEnd(Ruling rule) => Math.Min(rule.Y1, rule.Y2);

    private static double UpperEnd(Ruling rule) => Math.Max(rule.Y1, rule.Y2);

    private static bool IsWithin(double place, double from, double to) =>
        place > from - Tolerance && place < to + Tolerance;
}
