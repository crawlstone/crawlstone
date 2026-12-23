using Crawlstone.Components.Ui.Foundations;

namespace Crawlstone.Features.Playground.Pages;

// The buttons of one action, which focus goes back to after it moved
internal sealed class ActionRow
{
    public Button? Up { get; set; }

    public Button? Down { get; set; }

    public Button? Remove { get; set; }
}
