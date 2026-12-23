using Crawlstone.Components.Ui.Overlays;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

// A palette entry from outside the library, derived through the copy constructor a record keeps protected
public sealed record ForeignCommandEntry : CommandEntry
{
    public ForeignCommandEntry()
        : base(new CommandItem(nameof(ForeignCommandEntry)))
    {
    }
}
