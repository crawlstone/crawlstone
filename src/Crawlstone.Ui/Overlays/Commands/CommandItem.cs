using Crawlstone.Ui.Foundations.Icons;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Overlays.Commands;

/// <summary>
/// One command of a <see cref="CommandPalette"/>, shown while its text matches what was typed.
/// Running it by click or Enter closes the palette, then raises <see cref="OnSelect"/>.
/// </summary>
/// <param name="Text">The command as a verb and its object ("Open inbox"); the palette searches this text.</param>
/// <param name="Icon">The icon before the text.</param>
/// <param name="Shortcut">Keys pressed together, joined by "+" ("Ctrl+N"), as key caps; the palette binds none.</param>
/// <param name="Disabled">Shown but skipped by the arrows, and never run.</param>
/// <param name="Checked">
/// Whether this choice of a set, such as a theme, is in effect now, <c>null</c> for a plain command.
/// <c>true</c> or <c>false</c> gives the command a check slot before its icon, and <c>aria-checked</c>.
/// </param>
/// <param name="OnSelect">
/// Raised once the palette closed.
/// Create it with <c>EventCallback.Factory.Create(this, ...)</c>, so the page renders again after the command.
/// </param>
public sealed record CommandItem(
    string Text,
    IconName? Icon = null,
    string? Shortcut = null,
    bool Disabled = false,
    bool? Checked = null,
    EventCallback OnSelect = default
) : CommandEntry;
