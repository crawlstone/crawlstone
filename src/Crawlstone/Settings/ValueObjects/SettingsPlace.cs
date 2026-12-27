using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Settings.ValueObjects;

/// <summary>
/// One entry in the list of settings, with an address of its own.
/// </summary>
/// <param name="Title">The name in the list, from which the address is made.</param>
/// <param name="Icon">The icon beside the title.</param>
/// <param name="Group">What its group in the list is about.</param>
/// <param name="Sections">The configuration sections shown there, from the top down.</param>
public sealed record SettingsPlace(
    string Title,
    IconName Icon,
    string Group,
    IReadOnlyList<string> Sections
)
{
    public string Slug => Title.ToLowerInvariant().Replace(' ', '-');

    public string Href => $"/settings/{Slug}";
}
