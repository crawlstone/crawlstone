namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// One entry of a <see cref="CommandPalette"/>'s items: a <see cref="CommandItem"/>, or a <see cref="CommandGroup"/>
/// of them under a heading. The palette takes them as a list, so its arrows follow the order the list gives.
/// </summary>
public abstract record CommandEntry
{
    // Bars other assemblies but for the protected copy constructor (CS8878), so see UnknownEntryException
    private protected CommandEntry()
    {
    }
}
