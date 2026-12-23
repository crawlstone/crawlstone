namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// One entry of a <see cref="DropdownMenu"/>'s items: a <see cref="DropdownMenuItem"/>, a
/// <see cref="DropdownMenuLabel"/> or a <see cref="DropdownMenuSeparator"/>. The menu takes them as a list, so its
/// keys follow the order the list gives, whatever markup builds it.
/// </summary>
public abstract record DropdownMenuEntry
{
    // Bars other assemblies but for the protected copy constructor (CS8878), so see UnknownEntryException
    private protected DropdownMenuEntry()
    {
    }
}
