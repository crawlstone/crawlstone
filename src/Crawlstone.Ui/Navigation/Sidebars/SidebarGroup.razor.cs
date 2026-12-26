using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Navigation.Sidebars;

/// <summary>
/// A list of <see cref="SidebarItem"/>s under a heading; in a collapsed sidebar only screen readers read the heading.
/// </summary>
public partial class SidebarGroup
{
    private readonly string _headingId = ElementIds.Next("sidebar-group");

    [CascadingParameter]
    private Sidebar? Owner { get; set; }

    /// <summary>
    /// The group's name ("Workspace"), shown above it and naming its list.
    /// </summary>
    [Parameter]
    public string? Heading { get; set; }

    /// <summary>
    /// The <see cref="SidebarItem"/>s.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // The utility alone, since the heading's own styles would outweigh it
    private string HeadingClass =>
        Owner is { Collapsed: true }
            ? "sr-only"
            : "sidebar-group-heading";
}
