using Crawlstone.Components.Ui.Foundations;

namespace Crawlstone.Components.Shell.Navigation;

public sealed record NavEntry(
    string Title,
    string Href,
    IconName Icon,
    char Shortcut,
    bool IsConfiguration = false
)
{
    // The root entry is active on the root alone, every other one on the pages below it too ("/jobs/42")
    public bool IsActiveAt(string path) =>
        Href == NavEntries.Home
            ? path == Href
            : path == Href || path.StartsWith($"{Href}/", StringComparison.Ordinal);
}
