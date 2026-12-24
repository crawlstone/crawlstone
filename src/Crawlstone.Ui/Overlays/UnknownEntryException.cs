using Crawlstone.Ui.Overlays.Commands;
using Crawlstone.Ui.Overlays.Menus;

namespace Crawlstone.Ui.Overlays;

/// <summary>
/// Thrown when a <see cref="DropdownMenu"/> or a <see cref="CommandPalette"/> is given an entry of a type it does not
/// know how to show: one derived outside this library, which a record's protected copy constructor allows.
/// </summary>
public sealed class UnknownEntryException(string component, Type entry) : InvalidOperationException(
    $"{component} cannot show an entry of type {entry.Name}; pass the entry records Crawlstone.Ui defines.");
