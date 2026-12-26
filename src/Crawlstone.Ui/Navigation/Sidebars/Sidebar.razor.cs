using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Navigation.Sidebars;

/// <summary>
/// The app's side navigation: <see cref="SidebarGroup"/>s under a header with a toggle that collapses it to icons.
/// Collapsed, the labels stay for screen readers.
/// </summary>
public partial class Sidebar
{
    private readonly string _contentId = ElementIds.Next("sidebar-content");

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
    /// Beside the toggle while the sidebar is expanded, such as the workspace's name or the logo.
    /// </summary>
    [Parameter]
    public RenderFragment? Header { get; set; }

    /// <summary>
    /// Above the toggle while the sidebar is collapsed, such as the logo's icon alone.
    /// </summary>
    [Parameter]
    public RenderFragment? CollapsedHeader { get; set; }

    /// <summary>
    /// Below the groups in both states, such as the signed-in person; it fits the collapsed width.
    /// </summary>
    [Parameter]
    public RenderFragment? Footer { get; set; }

    [Parameter]
    public bool Collapsed { get; set; }

    [Parameter]
    public EventCallback<bool> CollapsedChanged { get; set; }

    private string State =>
        Collapsed
            ? "collapsed"
            : "expanded";

    private IconName ToggleIcon =>
        Collapsed
            ? IconName.PanelLeft
            : IconName.PanelLeftClose;

    private async Task ToggleAsync()
    {
        Collapsed = !Collapsed;
        await CollapsedChanged.InvokeAsync(Collapsed);
    }
}
