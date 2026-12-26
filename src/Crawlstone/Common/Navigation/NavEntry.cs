using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Common.Navigation;

/// <summary>
/// A page in the sidebar.
/// </summary>
/// <param name="Title">The name the sidebar shows.</param>
/// <param name="Href">The path of the page.</param>
/// <param name="Icon">The icon beside the title.</param>
/// <param name="Shortcut">The letter that follows g to open the page.</param>
/// <param name="IsConfiguration">Whether the page belongs to the configuration pages.</param>
public sealed record NavEntry(
    string Title,
    string Href,
    IconName Icon,
    char Shortcut,
    bool IsConfiguration = false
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
