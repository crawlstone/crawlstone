namespace Crawlstone.Ui.Overlays.Menus;

/// <summary>
/// One entry of a <see cref="DropdownMenu"/>: an item, a radio item, a label or a separator.
/// The menu's keys follow the order of the list it is given.
/// </summary>
public abstract record DropdownMenuEntry
{
    // Bars other assemblies but for the protected copy constructor (CS8878), so see UnknownEntryException
    private protected DropdownMenuEntry()
    {
    }
}
