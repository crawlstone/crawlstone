using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Tests.Components.Ui.Foundations.Support;

namespace Crawlstone.Tests.Components.Ui.Foundations;

public class KbdGroupTests : FoundationsTestBase
{
    [Fact]
    public void Renders_The_Keys_Pressed_Together_Inside_One_Kbd_Element()
    {
        // Act
        var cut = Render<KbdGroup>(parameters => parameters
            .AddChildContent<Kbd>(key => key.AddChildContent(Foundations.Modifier))
            .AddChildContent<Kbd>(key => key.AddChildContent(Foundations.Key)));

        // Assert
        cut.Find(".kbd-group").TagName.Should().Be("KBD");
        cut.FindAll(".kbd-group > kbd.kbd").Should().HaveCount(2);
        cut.FindAll(".kbd-group > kbd.kbd")[0].TextContent.Should().Be(Foundations.Modifier);
        cut.FindAll(".kbd-group > kbd.kbd")[1].TextContent.Should().Be(Foundations.Key);
    }
}
