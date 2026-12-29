using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Content.Documents.Excel;

/// <summary>
/// Tells from a number format what its numbers stand for.
/// </summary>
public static partial class ExcelFormats
{
    /// <summary>
    /// The meaning of a format by its code, or by its number when it is one of Excel's own and has no code.
    /// </summary>
    public static ExcelFormat Of(uint id, string? code) =>
        code is null
            ? OfNumber(id)
            : OfCode(code);

    private static ExcelFormat OfNumber(uint id) =>
        id switch
        {
            9 or 10 => ExcelFormat.Percent,
            46 => ExcelFormat.Duration,
            (>= 14 and <= 22) or 45 or 47 => ExcelFormat.Date,
            _ => ExcelFormat.Number
        };

    private static ExcelFormat OfCode(string code)
    {
        if (Elapsed().IsMatch(code)) return ExcelFormat.Duration;

        var symbols = Literal().Replace(code, "").Split(';')[0];
        if (symbols.Contains('%')) return ExcelFormat.Percent;

        return symbols.AsSpan().ContainsAny("dmyhsDMYHS")
            ? ExcelFormat.Date
            : ExcelFormat.Number;
    }

    // `[h]:mm` counts on past a day
    [GeneratedRegex(@"\[(h+|m+|s+)\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Elapsed();

    // Quoted text, an escaped character, a color or a currency
    [GeneratedRegex("""
        "[^"]*"|\\.|[_*].|\[[^\]]*\]
        """, RegexOptions.CultureInvariant)]
    private static partial Regex Literal();
}
