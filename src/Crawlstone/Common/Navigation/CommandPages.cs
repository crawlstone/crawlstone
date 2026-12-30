using Crawlstone.Components.Accounts;
using Crawlstone.Dashboard.Common.Commands;
using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Common.Navigation;

/// <summary>
/// What the command palette opens.
/// </summary>
public static class CommandPages
{
    public static IReadOnlyList<CommandPage> All { get; } =
    [
        .. NavEntries.All.Select(entry => new CommandPage(entry.Title, entry.Href, entry.Icon, entry.Shortcut)),
        new("Account", AccountPage.Route, IconName.User)
    ];

    public static IReadOnlyList<CommandPage> Actions { get; } =
    [
        new("Issue API key", "/api-keys?action=issue", IconName.KeyRound),
        new("New scrape", "/playground", IconName.FlaskConical)
    ];
}
