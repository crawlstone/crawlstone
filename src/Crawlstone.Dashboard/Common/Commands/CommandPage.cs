using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Dashboard.Common.Commands;

/// <summary>
/// A page the command palette opens.
/// </summary>
/// <param name="Title">The name the palette shows.</param>
/// <param name="Href">Where the page is.</param>
/// <param name="Icon">The icon beside the title.</param>
/// <param name="Shortcut">The letter that follows g to open the page, <c>null</c> for none.</param>
public sealed record CommandPage(string Title, string Href, IconName Icon, char? Shortcut = null)
{
    /// <summary>
    /// The letter as its key shows it.
    /// </summary>
    public string? Key => Shortcut?.ToString().ToUpperInvariant();
}
