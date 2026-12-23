using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Foundations;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// One action of a <see cref="DropdownMenu"/>; selecting it by click, Enter or Space closes the menu. It takes no
/// class or attributes: the menu styles its items alike.
/// </summary>
/// <param name="Text">The action, as a verb ("Rename"); a typed letter moves to the next item it starts with.</param>
/// <param name="Icon">The icon before the text.</param>
/// <param name="Shortcut">Keys pressed together, joined by "+" ("Ctrl+D"), as key caps; the menu binds none.</param>
/// <param name="Disabled">Shown but skipped by the arrows and the pointer, and never selected.</param>
/// <param name="Destructive">Removes or overwrites something: its icon turns red, the text stays neutral.</param>
/// <param name="OnSelect">
/// Raised once the menu closed, so focus is back on the trigger before the action moves it. Create it with
/// <c>EventCallback.Factory.Create(this, ...)</c>, so the page renders again after the action.
/// </param>
public sealed record DropdownMenuItem(
    string Text,
    IconName? Icon = null,
    string? Shortcut = null,
    bool Disabled = false,
    bool Destructive = false,
    EventCallback OnSelect = default
) : DropdownMenuEntry, IDropdownMenuAction;
