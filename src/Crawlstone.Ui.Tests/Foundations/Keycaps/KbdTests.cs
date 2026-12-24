using Crawlstone.Ui.Foundations.Keycaps;
using Crawlstone.Ui.Tests.Foundations.Support;

namespace Crawlstone.Ui.Tests.Foundations.Keycaps;

public class KbdTests : FoundationsTestBase
{
    [Fact]
    public void Renders_The_Key_In_A_Kbd_Element()
    {
        // Act
        var cut = Render<Kbd>(parameters => parameters.AddChildContent(Foundations.Key));

        // Assert
        cut.MarkupMatches($"""<kbd class="kbd">{Foundations.Key}</kbd>""");
    }
}
