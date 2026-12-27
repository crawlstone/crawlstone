using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.DataDisplay.Panels;

/// <summary>
/// A raised surface for one part of a page, under a heading that names it.
/// </summary>
public partial class Panel
{
    private readonly string _titleId = ElementIds.Next("panel-title");

    /// <summary>
    /// The heading, which also names the section; null for a surface alone.
    /// </summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>
    /// A sentence under the heading.
    /// </summary>
    [Parameter]
    public string? Description { get; set; }

    /// <summary>
    /// What can be done with the whole part, at the end of the heading's row.
    /// </summary>
    [Parameter]
    public RenderFragment? Actions { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Leaves out the padding around the content, for rows that reach the edges.
    /// </summary>
    [Parameter]
    public bool Flush { get; set; }
}
