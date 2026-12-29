using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Crawlstone.Engine.Tests.Content.Documents.Support;

// Workbooks with the number formats the tests need, written with the Open XML SDK
public static class ExcelSources
{
    // Places in the list of formats
    public const uint Percent = 1;

    public const uint Date = 2;

    public const uint Clock = 3;

    public const uint Elapsed = 4;

    public const uint Euro = 5;

    public static byte[] Of(params (string Name, Row[] Rows)[] sheets) => Of(countsFrom1904: false, sheets);

    public static byte[] Of(bool countsFrom1904, params (string Name, Row[] Rows)[] sheets)
    {
        using var file = new MemoryStream();

        using (var document = SpreadsheetDocument.Create(file, SpreadsheetDocumentType.Workbook))
        {
            document.PackageProperties.Title = "Prices";

            var workbook = document.AddWorkbookPart();
            workbook.AddNewPart<WorkbookStylesPart>().Stylesheet = NewStyles();
            workbook.AddNewPart<SharedStringTablePart>().SharedStringTable = NewStrings();

            var list = new Sheets();
            foreach (var (index, (name, rows)) in sheets.Index())
            {
                var part = workbook.AddNewPart<WorksheetPart>();
                part.Worksheet = new Worksheet(new SheetData(rows));
                list.Append(NewSheet(name, (uint)index + 1, workbook.GetIdOfPart(part)));
            }

            workbook.Workbook = new Workbook(new WorkbookProperties { Date1904 = countsFrom1904 }, list);
        }

        return file.ToArray();
    }

    public static Row Row(params Cell[] cells) => new(cells);

    public static Cell Text(string text, string? at = null) =>
        new(new InlineString(new Text(text)))
        {
            CellReference = at,
            DataType = CellValues.InlineString
        };

    // The first is "Pump" in two runs, with how to pronounce it
    public static Cell Shared(int index) => Value($"{index}", CellValues.SharedString);

    public static Cell Number(string value, uint format = 0) =>
        new(new CellValue(value))
        {
            StyleIndex = format
        };

    public static Cell Value(string value, CellValues type) =>
        new(new CellValue(value))
        {
            DataType = type
        };

    private static Sheet NewSheet(string name, uint number, string id) =>
        new()
        {
            Name = name,
            SheetId = number,
            Id = id
        };

    private static SharedStringTable NewStrings() =>
        new(new SharedStringItem(
            new Run(new Text("Pu")),
            new Run(new Text("mp")),
            new PhoneticRun(new Text("pampu")) { BaseTextStartIndex = 0, EndingBaseIndex = 4 }));

    private static Stylesheet NewStyles() =>
        new(
            new NumberingFormats(
                new NumberingFormat { NumberFormatId = 164, FormatCode = "[h]:mm" },
                new NumberingFormat { NumberFormatId = 165, FormatCode = "#,##0.00\\ \"days\";[Red]-0.00 [$€-407]" }),
            new CellFormats(Format(0), Format(9), Format(14), Format(20), Format(164), Format(165)));

    private static CellFormat Format(uint id) =>
        new()
        {
            NumberFormatId = id
        };
}
