using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Foundations;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// One command of a <see cref="CommandPalette"/>, shown while its text matches what was typed; running it by click or
/// Enter closes the palette, then raises <see cref="OnSelect"/>. It takes no class or attributes: the palette styles
/// its commands alike.
/// </summary>
/// <param name="Text">The command as a verb and its object ("Open inbox"); the palette searches this text.</param>
/// <param name="Icon">The icon before the text.</param>
/// <param name="Shortcut">Keys pressed together, joined by "+" ("Ctrl+N"), as key caps; the palette binds none.</param>
/// <param name="Disabled">Shown but skipped by the arrows, and never run.</param>
/// <param name="Checked">
/// For one choice of a set, such as a theme: true or false gives the command the menu's check slot before its icon,
/// with the check and <c>aria-checked</c> on the choice in effect now; null, the default, for a plain command.
/// </param>
/// <param name="OnSelect">
/// Raised once the palette closed. Create it with <c>EventCallback.Factory.Create(this, ...)</c>, so the page renders
/// again after the command.
/// </param>
public sealed record CommandItem(
    string Text,
    IconName? Icon = null,
    string? Shortcut = null,
    bool Disabled = false,
    bool? Checked = null,
    EventCallback OnSelect = default
) : CommandEntry;
