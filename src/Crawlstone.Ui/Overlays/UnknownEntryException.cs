using Crawlstone.Ui.Overlays.Commands;
using Crawlstone.Ui.Overlays.Menus;

namespace Crawlstone.Ui.Overlays;

/// <summary>
/// Thrown when a <see cref="DropdownMenu"/> or <see cref="CommandPalette"/> gets an entry type it cannot show.
/// Such a type was derived outside this library.
/// </summary>
public sealed class UnknownEntryException(string component, Type entry) : InvalidOperationException(
    $"{component} cannot show an entry of type {entry.Name}; pass the entry records Crawlstone.Ui defines.");
