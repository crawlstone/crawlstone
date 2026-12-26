namespace Crawlstone.Ui.Overlays.Commands;

/// <summary>
/// One entry of a <see cref="CommandPalette"/>: a <see cref="CommandItem"/>, or a <see cref="CommandGroup"/> of them.
/// The palette's arrows follow the order of the list it is given.
/// </summary>
public abstract record CommandEntry
{
    // Bars other assemblies but for the protected copy constructor (CS8878), so see UnknownEntryException
    private protected CommandEntry()
    {
    }
}
