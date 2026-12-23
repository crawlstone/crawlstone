using Crawlstone.Components.Ui.Overlays;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

// A menu entry from outside the library, derived through the copy constructor a record keeps protected
public sealed record ForeignMenuEntry : DropdownMenuEntry
{
    public ForeignMenuEntry()
        : base(new DropdownMenuSeparator())
    {
    }
}
