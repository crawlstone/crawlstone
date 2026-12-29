namespace Crawlstone.Engine.Content.Documents.Excel;

/// <summary>
/// What a number of a cell stands for.
/// </summary>
public enum ExcelFormat
{
    /// <summary>
    /// A number as it is.
    /// </summary>
    Number,
    /// <summary>
    /// A share of one, shown in percent.
    /// </summary>
    Percent,
    /// <summary>
    /// A day, a time of day or both.
    /// </summary>
    Date,
    /// <summary>
    /// A time span, which may be longer than a day.
    /// </summary>
    Duration
}
