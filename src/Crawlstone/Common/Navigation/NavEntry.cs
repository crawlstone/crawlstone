using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Common.Navigation;

/// <summary>
/// A page in the sidebar.
/// </summary>
/// <param name="Title">The name the sidebar shows.</param>
/// <param name="Href">The path of the page.</param>
/// <param name="Icon">The icon beside the title.</param>
/// <param name="Shortcut">The letter that follows g to open the page.</param>
/// <param name="Group">What its group in the sidebar is for, <c>null</c> for the page above all groups.</param>
public sealed record NavEntry(
    string Title,
    string Href,
    IconName Icon,
    char Shortcut,
    string? Group = null
)
{
    /// <summary>
    /// Whether the entry is marked as active on <c>path</c>.
    /// </summary>
    // The root entry is active on the root alone, every other one on the pages below it too ("/jobs/42")
    public bool IsActiveAt(string path) =>
        Href == NavEntries.Home
            ? path == Href
            : path == Href || path.StartsWith($"{Href}/", StringComparison.Ordinal);
}
