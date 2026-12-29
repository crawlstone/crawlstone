using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Crawlstone.Engine.Content.Documents.Excel;

/// <summary>
/// What the cells of a workbook say, with dates and shares as a reader sees them.
/// </summary>
public sealed class ExcelValues
{
    // Days between the two dates a workbook may count from, 1900 and 1904
    private const int DaysOf1904 = 1_462;

    // The first day .NET has no date for
    private const double MaxDays = 2_958_466;

    private const double SecondsOfDay = 86_400;

    private readonly IReadOnlyList<string> _shared;

    private readonly IReadOnlyList<ExcelFormat> _formats;

    private readonly int _firstDay;

    public ExcelValues(WorkbookPart workbook)
    {
        _shared = SharedOf(workbook.SharedStringTablePart);
        _formats = FormatsOf(workbook.WorkbookStylesPart?.Stylesheet);
        _firstDay = workbook.Workbook?.WorkbookProperties?.Date1904?.Value is true ? DaysOf1904 : 0;
    }

    public string TextOf(Cell cell)
    {
        var type = cell.DataType?.Value;
        if (type == CellValues.InlineString) return TextOf(cell.InlineString);

        var value = cell.CellValue?.Text ?? "";
        if (type == CellValues.SharedString) return SharedAt(value);
        if (type == CellValues.Boolean) return value == "1" ? "TRUE" : "FALSE";

        var isNumber = type is null || type == CellValues.Number;
        return isNumber && double.TryParse(value, CultureInfo.InvariantCulture, out var number)
            ? TextOf(number, FormatOf(cell))
            : value;
    }

    private string TextOf(double number, ExcelFormat format)
    {
        var days = number + _firstDay;

        return format switch
        {
            ExcelFormat.Percent => $"{NumberOf(number * 100)}%",
            ExcelFormat.Duration when Math.Abs(number) < MaxDays => DurationOf(number),
            ExcelFormat.Date when number >= 0 && days < MaxDays => DateOf(number, days),
            _ => NumberOf(number)
        };
    }

    // As Excel shows 15 digits: 0.1 + 0.2 is 0.3
    private static string NumberOf(double number)
    {
        var text = number.ToString("G15", CultureInfo.InvariantCulture);

        // Without an exponent, unless the number is so small that nothing would be left of it
        return Math.Abs(number) > 1e-10
            && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var written)
            ? written.ToString(CultureInfo.InvariantCulture)
            : text;
    }

    private static string DurationOf(double days)
    {
        var seconds = (long)Math.Round(Math.Abs(days) * SecondsOfDay);
        var sign = days < 0 ? "-" : "";

        return string.Create(
            CultureInfo.InvariantCulture, $"{sign}{seconds / 3_600}:{seconds / 60 % 60:00}:{seconds % 60:00}");
    }

    private static string DateOf(double number, double days)
    {
        var date = DateTime
            .FromOADate(Math.Floor(days))
            .AddSeconds(Math.Round((days - Math.Floor(days)) * SecondsOfDay));

        var format = date.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss";
        if (number < 1) format = "HH:mm:ss";

        return date.ToString(format, CultureInfo.InvariantCulture);
    }

    private string SharedAt(string index) =>
        int.TryParse(index, CultureInfo.InvariantCulture, out var place) && place >= 0 && place < _shared.Count
            ? _shared[place]
            : "";

    private ExcelFormat FormatOf(Cell cell)
    {
        var style = cell.StyleIndex?.Value ?? 0;

        return style < _formats.Count
            ? _formats[(int)style]
            : ExcelFormat.Number;
    }

    private static IReadOnlyList<string> SharedOf(SharedStringTablePart? part)
    {
        if (part is null) return [];

        var texts = new List<string>();
        using var reader = OpenXmlReader.Create(part);

        while (reader.Read())
        {
            if (reader.ElementType == typeof(SharedStringItem) && reader.IsStartElement)
                texts.Add(TextOf((SharedStringItem)reader.LoadCurrentElement()!));
        }

        return texts;
    }

    // Without how to pronounce it, which Japanese files tell in the same place
    private static string TextOf(RstType? text)
    {
        var parts = (text?.Elements<Run>() ?? [])
            .Select(run => run.Text?.Text)
            .Prepend(text?.Text?.Text);

        return string.Concat(parts);
    }

    private static IReadOnlyList<ExcelFormat> FormatsOf(Stylesheet? styles)
    {
        var codes = new Dictionary<uint, string?>();

        foreach (var format in styles?.NumberingFormats?.Elements<NumberingFormat>() ?? [])
        {
            if (format.NumberFormatId?.Value is { } id) codes[id] = format.FormatCode?.Value;
        }

        return
        [
            .. (styles?.CellFormats?.Elements<CellFormat>() ?? [])
                .Select(format => format.NumberFormatId?.Value ?? 0)
                .Select(id => ExcelFormats.Of(id, codes.GetValueOrDefault(id)))
        ];
    }
}
