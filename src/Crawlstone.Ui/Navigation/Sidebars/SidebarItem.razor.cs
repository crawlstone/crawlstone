using System.Globalization;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Navigation.Sidebars;

/// <summary>
/// A link of the sidebar with an icon, a label and an optional count or status dot.
/// The app says which item is <see cref="Active"/>, since the UI components read no route.
/// While the sidebar is collapsed, a Tooltip shows the label on hover and keyboard focus.
/// </summary>
public partial class SidebarItem
{
    [CascadingParameter]
    private Sidebar? Owner { get; set; }

    [Parameter, EditorRequired]
    public string Href { get; set; } = "";

    /// <summary>
    /// The icon that stands for the item, the only mark left while the sidebar is collapsed.
    /// </summary>
    [Parameter, EditorRequired]
    public IconName Icon { get; set; }

    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>
    /// The item of the page shown now; it reads as the current page (<c>aria-current="page"</c>).
    /// </summary>
    [Parameter]
    public bool Active { get; set; }

    /// <summary>
    /// A number of things waiting there, shown muted at the end in the culture's grouping ("1,204").
    /// </summary>
    [Parameter]
    public int? Count { get; set; }

    /// <summary>
    /// A state dot at the end, which <see cref="StatusLabel"/> names.
    /// </summary>
    [Parameter]
    public Tone? Status { get; set; }

    /// <summary>
    /// The state's name for screen readers ("Unread"), so the dot never says it by color alone.
    /// </summary>
    [Parameter]
    public string? StatusLabel { get; set; }

    private bool IsCollapsed => Owner is { Collapsed: true };

    // Collapsed, the text stays for screen readers only; the utility alone, since a part's own styles would outweigh it
    private string PartClass(string part) =>
        IsCollapsed
            ? "sr-only"
            : part;

    private static string CountText(int count) => count.ToString("N0", CultureInfo.CurrentCulture);
}
