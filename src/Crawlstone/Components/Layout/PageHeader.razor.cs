using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Layout;

/// <summary>The head of every page: its heading and the browser tab's title.</summary>
public partial class PageHeader
{
    public const string CrumbSection = "page-crumb";

    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    /// <summary>The page's name in the top bar's trail, where its heading is that of the page above.</summary>
    [Parameter]
    public string? Crumb { get; set; }

    /// <summary>The page's own actions, at the end of the heading's row.</summary>
    [Parameter]
    public RenderFragment? Actions { get; set; }
}
