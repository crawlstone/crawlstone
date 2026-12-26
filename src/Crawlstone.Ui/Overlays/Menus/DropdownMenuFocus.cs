namespace Crawlstone.Ui.Overlays.Menus;

// Where focus goes once a dropdown menu shows
internal enum DropdownMenuFocus
{
    // The menu itself, for a pointer or code that opened it: no item is highlighted yet
    Menu,

    First,

    Last
}
