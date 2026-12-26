using UglyToad.PdfPig.Core;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// The rows and columns of the ruled cells of a table; each place belongs to one cell or none.
/// </summary>
public sealed class PdfGrid
{
    // Rules this close, in points, are the two sides of one line
    private const double Tolerance = 3;

    /// <summary>
    /// The most places a grid can have; a drawing has more.
    /// </summary>
    public const int MaxPlaces = 10_000;

    // The cells of a table fill each of its rows from the first to the last, the boxes of a drawing stand apart
    private const double MinCover = 0.85;

    // Rows may be shorter than the others, as the sums of an invoice are, but not most of them
    private const double MinShare = 0.5;

    private readonly double[] _columns;

    // From the top of the page down, so the first row has the smallest edge
    private readonly double[] _rows;

    private readonly PdfPlace?[,] _places;

    private PdfGrid(double[] columns, double[] rows)
    {
        _columns = columns;
        _rows = rows;
        _places = new PdfPlace?[rows.Length - 1, columns.Length - 1];
    }

    /// <summary>
    /// The places where cells start.
    /// </summary>
    public IEnumerable<PdfPlace> Places => _places
        .Cast<PdfPlace?>()
        .OfType<PdfPlace>()
        .Distinct();

    /// <summary>
    /// The grid of these cells, or null when there is none a reader could follow.
    /// </summary>
    public static PdfGrid? Of(IReadOnlyList<PdfRectangle> cells)
    {
        var columns = EdgesOf(cells.SelectMany(cell => new[] { cell.Left, cell.Right }));
        var rows = EdgesOf(cells.SelectMany(cell => new[] { -cell.Top, -cell.Bottom }));
        if (rows.Length < 3 || columns.Length < 3) return null;
        if (cells.Count > MaxPlaces || (long)rows.Length * columns.Length > MaxPlaces) return null;

        var grid = new PdfGrid(columns, rows);
        var covered = 0d;

        // A frame around other cells is larger than they are, and no cell itself
        foreach (var cell in cells.OrderBy(cell => cell.Width * cell.Height))
        {
            if (grid.TryAdd(cell)) covered += cell.Width * cell.Height;
        }

        var isFilled = covered >= MinCover * grid.Extent()
            && covered >= MinShare * (columns[^1] - columns[0]) * (rows[^1] - rows[0]);

        return isFilled
            ? grid
            : null;
    }

    /// <summary>
    /// Where the cell that holds a point starts, or null outside of all cells.
    /// </summary>
    public PdfPlace? PlaceOf(PdfPoint point)
    {
        var (row, column) = (IndexOf(_rows, -point.Y), IndexOf(_columns, point.X));

        return row is null || column is null
            ? null
            : _places[row.Value, column.Value];
    }

    // The area between the first and the last cell of each row, and all of one that holds none
    private double Extent()
    {
        var extent = 0d;

        for (var row = 0; row < _rows.Length - 1; row++)
        {
            var filled = Enumerable
                .Range(0, _columns.Length - 1)
                .Where(column => _places[row, column] is not null)
                .DefaultIfEmpty(-1)
                .ToList();
            var width = filled[0] < 0
                ? _columns[^1] - _columns[0]
                : _columns[filled[^1] + 1] - _columns[filled[0]];

            extent += width * (_rows[row + 1] - _rows[row]);
        }

        return extent;
    }

    private bool TryAdd(PdfRectangle cell)
    {
        var (left, right) = (Nearest(_columns, cell.Left), Nearest(_columns, cell.Right));
        var (top, bottom) = (Nearest(_rows, -cell.Top), Nearest(_rows, -cell.Bottom));
        var places = Enumerable
            .Range(top, bottom - top)
            .SelectMany(row => Enumerable.Range(left, right - left), (row, column) => new PdfPlace(row, column))
            .ToList();
        if (places.Count == 0 || places.Any(place => _places[place.Row, place.Column] is not null)) return false;

        foreach (var place in places)
        {
            _places[place.Row, place.Column] = places[0];
        }

        return true;
    }

    private static double[] EdgesOf(IEnumerable<double> sides)
    {
        var edges = new List<double>();

        foreach (var side in sides.Order())
        {
            if (edges.Count == 0 || side - edges[^1] > Tolerance) edges.Add(side);
        }

        return [.. edges];
    }

    private static int? IndexOf(double[] edges, double value)
    {
        var found = Array.BinarySearch(edges, value);
        var index = (found < 0 ? ~found : found) - 1;

        return index >= 0 && index < edges.Length - 1
            ? index
            : null;
    }

    private static int Nearest(double[] edges, double side)
    {
        var found = Array.BinarySearch(edges, side);
        if (found >= 0) return found;

        var next = Math.Min(~found, edges.Length - 1);
        return next > 0 && side - edges[next - 1] < Math.Abs(edges[next] - side)
            ? next - 1
            : next;
    }
}
