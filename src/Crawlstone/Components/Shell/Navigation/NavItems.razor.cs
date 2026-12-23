using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Shell.Navigation;

/// <summary>The sidebar items of the dashboard's pages, the one shown now marked as current.</summary>
public partial class NavItems
{
    /// <summary>The path of the page shown now, without its query.</summary>
    [Parameter, EditorRequired]
    public string CurrentPath { get; set; } = "";
}
