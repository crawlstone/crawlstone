using Crawlstone.Ui.Overlays.Menus;

namespace Crawlstone.Ui.Tests.Overlays.Support;

// A menu entry from outside the library, derived through the copy constructor a record keeps protected
public sealed record ForeignMenuEntry : DropdownMenuEntry
{
    public ForeignMenuEntry()
        : base(new DropdownMenuSeparator())
    {
    }
}
