using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Navigation.Sidebars;

/// <summary>
/// The app's side navigation: <see cref="SidebarGroup"/>s under a header, folded to its icons while collapsed.
/// Its markup is the same in both states, so folding only clips the labels and no icon moves.
/// </summary>
public partial class Sidebar
{
    /// <summary>
    /// What the navigation holds, for screen readers ("Main").
    /// </summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>
    /// The <see cref="SidebarGroup"/>s.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Above the groups in both states, such as the logo; what stands past the collapsed width is clipped.
    /// </summary>
    [Parameter]
    public RenderFragment? Header { get; set; }

    /// <summary>
    /// Below the groups in both states, such as the signed-in person; it fits the collapsed width.
    /// </summary>
    [Parameter]
    public RenderFragment? Footer { get; set; }

    /// <summary>
    /// Whether only the icons show. The app holds the toggle, which stays in reach beside the page.
    /// </summary>
    [Parameter]
    public bool Collapsed { get; set; }

    private string State =>
        Collapsed
            ? "collapsed"
            : "expanded";
}
