namespace Crawlstone.Components.Ui.Overlays;

/// <summary>Where focus goes once a dropdown menu shows.</summary>
internal enum DropdownMenuFocus
{
    /// <summary>The menu itself, for a pointer or code that opened it: no item is highlighted yet.</summary>
    Menu,

    First,

    Last
}
