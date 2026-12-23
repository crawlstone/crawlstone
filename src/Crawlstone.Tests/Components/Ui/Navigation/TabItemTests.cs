using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Navigation;
using Crawlstone.Tests.Components.Ui.Navigation.Support;

namespace Crawlstone.Tests.Components.Ui.Navigation;

public class TabItemTests : NavigationTestBase
{
    [Fact]
    public void Renders_A_Tab_With_Its_Title_And_No_Icon()
    {
        // Act
        var cut = Render<Tabs>(parameters => parameters
            .AddChildContent<TabItem>(item => item.Showing(Navigation.Tabs[0])));

        // Assert
        cut.Tab(Navigation.Tabs[0]).GetAttribute("type").Should().Be("button");
        cut.Tab(Navigation.Tabs[0]).HasAttribute("disabled").Should().BeFalse();
        cut.Tab(Navigation.Tabs[0]).QuerySelector("svg").Should().BeNull();
    }

    [Fact]
    public void Given_An_Icon_The_Tab_Shows_It_Before_The_Title()
    {
        // Act
        var cut = Render<Tabs>(parameters => parameters
            .AddChildContent<TabItem>(item => item
                .Showing(Navigation.Tabs[0])
                .Add(part => part.Icon, Navigation.TabIcon)));

        // Assert
        cut.Tab(Navigation.Tabs[0]).FirstElementChild!.GetAttribute("data-icon").Should().Be(Navigation.TabIconSlug);
        cut.Tab(Navigation.Tabs[0]).FirstElementChild!.GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public void Given_Disabled_The_Tab_Is_Disabled()
    {
        // Act
        var cut = Render<Tabs>(parameters => parameters
            .AddChildContent<TabItem>(item => item.Showing(Navigation.Tabs[0]))
            .AddChildContent<TabItem>(item => item.Showing(Navigation.Tabs[1]).Add(part => part.Disabled, true)));

        // Assert
        cut.Tab(Navigation.Tabs[1]).HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_A_New_Title_The_Tab_Shows_It_In_The_Same_Render()
    {
        // Arrange
        var cut = Render<Tabs>(parameters => parameters.WithItems(Navigation.Tabs[0]));

        var renamed = Navigation.Tabs[0] with
        {
            Title = Navigation.Tabs[1].Title
        };

        // Act
        cut.Render(parameters => parameters.WithItems(renamed));

        // Assert
        cut.TabTitles().Should().Equal(Navigation.Tabs[1].Title);
    }

    [Fact]
    public void Given_A_Removed_Item_Its_Tab_And_Panel_Are_Gone()
    {
        // Arrange
        var cut = RenderTabs();

        // Act
        cut.Render(parameters => parameters.WithItems(Navigation.Tabs[0], Navigation.Tabs[2]));

        // Assert
        cut.TabTitles().Should().Equal(Navigation.Tabs[0].Title, Navigation.Tabs[2].Title);
        cut.FindAll("[role=tabpanel]").Should().HaveCount(2);
    }

    [Fact]
    public void Given_An_Item_Added_Before_The_Others_Its_Tab_Comes_First()
    {
        // Arrange
        var cut = Render<Tabs>(parameters => parameters.WithItems(Navigation.Tabs[1], Navigation.Tabs[2]));

        // Act
        cut.Render(parameters => parameters.WithItems(Navigation.Tabs));

        // Assert
        cut.TabTitles().Should().Equal(Navigation.Tabs.Select(tab => tab.Title));
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Tab()
    {
        // Act
        var cut = Render<Tabs>(parameters => parameters
            .AddChildContent<TabItem>(item => item
                .Showing(Navigation.Tabs[0])
                .Add(part => part.Class, Navigation.ExtraClass)
                .AddUnmatched("data-testid", Navigation.TestId)));

        // Assert
        cut.Tab(Navigation.Tabs[0]).ClassList.Should().Equal("tabs-trigger", Navigation.ExtraClass);
        cut.Tab(Navigation.Tabs[0]).GetAttribute("data-testid").Should().Be(Navigation.TestId);

        cut.Panel(Navigation.Tabs[0]).ClassList.Should().Equal("tabs-panel");
    }

    [Fact]
    public void Given_No_Tabs_Around_It_Rendering_Throws()
    {
        // Act & Assert
        FluentActions
            .Invoking(() => Render<TabItem>(item => item.Showing(Navigation.Tabs[0])))
            .Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*belongs inside Tabs*");
    }
}
