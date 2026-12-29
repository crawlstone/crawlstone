using Crawlstone.Engine.Content.Documents.Office;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Crawlstone.Engine.Content.Documents.Excel;

/// <summary>
/// Reads an Excel workbook: a heading and a table for each sheet, with the values Excel stored of its formulas.
/// </summary>
public static class ExcelParser
{
    // Cells of all tables, the empty ones between others included; a page may hold 600,000 nodes
    public const int MaxCells = 150_000;

    public static ParsedDocument Parse(Stream body)
    {
        using var package = OfficePackage.Open(body);
        using var document = SpreadsheetDocument.Open(package, OfficePackage.Settings);
        if (document.WorkbookPart is not { Workbook: { } workbook } main) throw OfficePackage.WithoutText();

        var html = new DocumentHtml();
        var values = new ExcelValues(main);
        var left = MaxCells;
        var isCut = false;

        foreach (var sheet in workbook.Descendants<Sheet>())
        {
            // A chart may be a sheet of its own
            if (sheet.Id?.Value is not { } id || main.GetPartById(id) is not WorksheetPart part) continue;

            html.Element("h2", sheet.Name?.Value ?? "");
            var table = ReadTable(part, values, left);
            Write(table, html);

            left -= table.Cells;
            isCut |= table.IsCut;
        }

        return new ParsedDocument(
            html.ToString(),
            OfficePackage.MetadataOf(document),
            isCut ? [$"Only the first {MaxCells} cells of the workbook were read."] : []);
    }

    // Row by row, since a sheet as a whole takes many times its size
    private static ExcelTable ReadTable(WorksheetPart part, ExcelValues values, int maxCells)
    {
        var table = new ExcelTable(maxCells);
        using var reader = OpenXmlReader.Create(part);

        while (reader.Read())
        {
            if (reader.ElementType != typeof(Row) || !reader.IsStartElement) continue;

            var row = (Row)reader.LoadCurrentElement()!;
            if (!table.TryAdd(CellsOf(row, values))) break;
        }

        return table;
    }

    private static SortedList<int, string> CellsOf(Row row, ExcelValues values)
    {
        var cells = new SortedList<int, string>();
        var column = 0;

        foreach (var cell in row.Elements<Cell>())
        {
            column = ColumnOf(cell.CellReference?.Value) ?? column + 1;
            var text = values.TextOf(cell);
            if (text.Length > 0) cells[column] = text;
        }

        return cells;
    }

    // `AB12` stands in column 28; without a name a cell follows the one before it
    private static int? ColumnOf(string? reference)
    {
        var column = 0;

        foreach (var letter in (reference ?? "").TakeWhile(char.IsAsciiLetterUpper).Take(3))
        {
            column = column * 26 + letter - 'A' + 1;
        }

        return column > 0
            ? column
            : null;
    }

    // Without line breaks: each is a node, and there would be more of them than of anything else
    private static void Write(ExcelTable table, DocumentHtml html)
    {
        if (table.Rows.Count == 0) return;

        html.Raw("<table>");

        foreach (var (index, row) in table.Rows.Index())
        {
            var tag = index == 0 ? "th" : "td";
            html.Raw("<tr>");

            foreach (var column in table.Columns)
            {
                html.Raw($"<{tag}>").Text(row.GetValueOrDefault(column, "")).Raw($"</{tag}>");
            }

            html.Raw("</tr>");
        }

        html.Raw("</table>\n");
    }
}
