using Crawlstone.Common.Navigation;
using Crawlstone.Components.Layout;
using Crawlstone.Components.Pages;

namespace Crawlstone.Tests.Components.Shell;

public class NotFoundPageTests : ComponentTestBase
{
    [Fact]
    public void Says_There_Is_No_Page_And_Offers_The_Way_Home()
    {
        // Act
        var cut = Render<NotFoundPage>();

        // Assert
        cut.Markup.Should().Contain("There is no page at this address.");
        cut.Find(".empty-state a").GetAttribute("href").Should().Be(NavEntries.Home);
    }
}
