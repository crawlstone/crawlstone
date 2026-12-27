using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Foundations.Indicators;
using Crawlstone.Ui.Tests.Foundations.Support;

namespace Crawlstone.Ui.Tests.Foundations.Indicators;

public class TagTests : FoundationsTestBase
{
    [Fact]
    public void Given_A_Kind_Its_Name_Stands_Beside_Its_Icon()
    {
        // Act
        var cut = Render<Tag>(parameters => parameters
            .Add(tag => tag.Hue, Hue.Teal)
            .Add(tag => tag.Icon, IconName.Search)
            .AddChildContent(Foundations.StateName));

        // Assert
        cut.Find(".tag").TextContent.Trim().Should().Be(Foundations.StateName);
        cut.Find(".tag").GetAttribute("data-hue").Should().Be("teal");
        cut.Find(".tag svg").GetAttribute("aria-hidden").Should().Be("true");
    }
}
