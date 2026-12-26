using System.Globalization;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// One column of a <see cref="DataTable{TItem}"/>: a title and each row's value or template.
/// It renders nothing itself: <see cref="UiComponentBase.Class"/> and further attributes land on its <c>th</c>.
/// <see cref="CellClass"/> lands on each of its cells.
/// </summary>
public class DataTableColumn<TItem> : UiComponentBase
{
    [CascadingParameter]
    private DataTable<TItem>? Owner { get; set; }

    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    /// <summary>
    /// The cell's value, written with <see cref="Format"/> in the current culture.
    /// </summary>
    [Parameter]
    public Func<TItem, object?>? Value { get; set; }

    /// <summary>
    /// A .NET format for the value ("N0" for counts, "d" for dates).
    /// </summary>
    [Parameter]
    public string? Format { get; set; }

    /// <summary>
    /// The cell's content, for anything more than a value: a link, a StatusDot, a RelativeTime.
    /// </summary>
    [Parameter]
    public RenderFragment<TItem>? Template { get; set; }

    [Parameter]
    public DataTableAlign Align { get; set; } = DataTableAlign.Start;

    /// <summary>
    /// Makes the title a button that sorts by this column; the table raises SortChanged.
    /// </summary>
    [Parameter]
    public bool Sortable { get; set; }

    /// <summary>
    /// The field a sort by this column names, which the source orders by; the title by default.
    /// </summary>
    [Parameter]
    public string? SortKey { get; set; }

    /// <summary>
    /// The column's share of the table's width, in percent; columns without one share what is left.
    /// </summary>
    [Parameter]
    public double? Width { get; set; }

    /// <summary>
    /// Classes added to each of the column's cells, such as <c>mono</c> for a reference.
    /// </summary>
    [Parameter]
    public string? CellClass { get; set; }

    internal string SortName => SortKey ?? Title;

    internal string HeaderClassNames => ClassNames("data-table-head");

    internal string CellClassNames =>
        string.IsNullOrWhiteSpace(CellClass)
            ? "data-table-cell"
            : $"data-table-cell {CellClass}";

    private DataTable<TItem> Table =>
        Owner ?? throw new InvalidOperationException(
            $"A {nameof(DataTableColumn<>)} belongs inside the Columns of a {nameof(DataTable<>)}.");

    private bool HasCells => Value is not null || Template is not null;

    // Cells keep a column built in code from empty ones; a misplaced column declares after the region, and throws
    protected override void OnParametersSet()
    {
        if (!HasCells)
        {
            throw new InvalidOperationException($"A {nameof(DataTableColumn<>)} needs a Value or a Template.");
        }

        Table.Declare(this);
    }

    internal string? Text(TItem item) =>
        Value?.Invoke(item) switch
        {
            IFormattable formattable => formattable.ToString(Format, CultureInfo.CurrentCulture),
            var value => value?.ToString()
        };
}
