using Crawlstone.Ui.Foundations.Icons;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Overlays.Menus;

/// <summary>
/// One choice of a set in a <see cref="DropdownMenu"/>, such as a theme, with a check before the chosen one.
/// The page sets <see cref="Checked"/> on one item of the set; selecting one closes the menu.
/// </summary>
/// <param name="Text">The choice ("Dark"); a typed letter moves to the next item it starts with.</param>
/// <param name="Checked">Whether this choice is in effect now.</param>
/// <param name="Icon">The icon before the text.</param>
/// <param name="Disabled">Shown but skipped by the arrows and the pointer, and never selected.</param>
/// <param name="OnSelect">
/// Raised once the menu closed.
/// Create it with <c>EventCallback.Factory.Create(this, ...)</c>, so the page can move <see cref="Checked"/>.
/// </param>
public sealed record DropdownMenuRadioItem(
    string Text,
    bool Checked,
    IconName? Icon = null,
    bool Disabled = false,
    EventCallback OnSelect = default
) : DropdownMenuEntry, IDropdownMenuAction;
