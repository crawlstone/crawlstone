using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Overlays.Popovers;

/// <summary>
/// One column of a chart with its numbers in a card above it, shown the moment the pointer is over the column.
/// Only a pointer reaches it, so the chart also has its numbers in a table.
/// </summary>
public partial class ChartTooltip
{
    private readonly string _anchor = $"--{ElementIds.Next("chart-tooltip")}";

    /// <summary>
    /// What the column stands for, such as its hour.
    /// </summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    [Parameter, EditorRequired]
    public IReadOnlyList<ChartTooltipRow> Rows { get; set; } = [];

    /// <summary>
    /// What the chart draws in the column.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    // The column is the card's anchor; a dashed name per instance keeps anchors apart
    private string AnchorStyle => $"anchor-name: {_anchor}";

    private string PositionStyle => $"position-anchor: {_anchor}";
}
