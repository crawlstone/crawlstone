using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Foundations;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// One choice of a set in a <see cref="DropdownMenu"/>, such as a theme: a <c>menuitemradio</c> whose
/// <c>aria-checked</c> says which one is chosen, so screen readers hear it, with a decorative check before the chosen
/// one. The page sets <see cref="Checked"/> on one item of the set; selecting one closes the menu like any item.
/// </summary>
/// <param name="Text">The choice ("Dark"); a typed letter moves to the next item it starts with.</param>
/// <param name="Checked">The choice in effect now.</param>
/// <param name="Icon">The icon before the text.</param>
/// <param name="Disabled">Shown but skipped by the arrows and the pointer, and never selected.</param>
/// <param name="OnSelect">
/// Raised once the menu closed, as an item's is. Create it with <c>EventCallback.Factory.Create(this, ...)</c>, so the
/// page renders again and can move <see cref="Checked"/>.
/// </param>
public sealed record DropdownMenuRadioItem(
    string Text,
    bool Checked,
    IconName? Icon = null,
    bool Disabled = false,
    EventCallback OnSelect = default
) : DropdownMenuEntry, IDropdownMenuAction;
