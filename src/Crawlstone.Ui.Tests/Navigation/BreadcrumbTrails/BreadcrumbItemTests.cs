using Crawlstone.Ui.Navigation.BreadcrumbTrails;
using Crawlstone.Ui.Tests.Navigation.Support;

namespace Crawlstone.Ui.Tests.Navigation.BreadcrumbTrails;

public class BreadcrumbItemTests : NavigationTestBase
{
    [Fact]
    public void Given_An_Href_An_Item_Before_The_Last_Links_To_It()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters
            .AddChildContent<BreadcrumbItem>(item => item.Showing(Navigation.Trail[0]))
            .AddChildContent<BreadcrumbItem>(item => item.Showing(Navigation.Trail[1])));

        // Assert
        cut.Links().Should().Equal(Navigation.Trail[0].Link);
    }

    [Fact]
    public void Given_No_Href_An_Item_Before_The_Last_Shows_Its_Name_As_Text()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters
            .AddChildContent<BreadcrumbItem>(item => item.AddChildContent(Navigation.Trail[0].Text))
            .AddChildContent<BreadcrumbItem>(item => item.Showing(Navigation.Trail[1])));

        // Assert
        cut.FindAll("a").Should().BeEmpty();

        cut.CrumbTexts().Should().Equal(Navigation.Trail[0].Text, Navigation.Trail[1].Text);
    }

    [Fact]
    public void Given_An_Href_On_The_Last_Item_It_Stays_Text()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters
            .AddChildContent<BreadcrumbItem>(item => item.Showing(Navigation.Trail[0])));

        // Assert
        cut.FindAll("a").Should().BeEmpty();

        cut.CurrentPage().TextContent.Trim().Should().Be(Navigation.Trail[0].Text);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_Its_List_Item()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters
            .AddChildContent<BreadcrumbItem>(item => item
                .Showing(Navigation.LongTrail[1])
                .Add(part => part.Class, Navigation.ExtraClass)
                .AddUnmatched("title", Navigation.LongTrail[1].Text)));

        // Assert
        cut.Crumbs()[0].ClassList.Should().Equal("breadcrumbs-item", Navigation.ExtraClass);
        cut.Crumbs()[0].GetAttribute("title").Should().Be(Navigation.LongTrail[1].Text);
    }

    [Fact]
    public void Given_No_Breadcrumbs_Around_It_Rendering_Throws()
    {
        // Act & Assert
        FluentActions
            .Invoking(() => Render<BreadcrumbItem>(item => item.Showing(Navigation.Trail[0])))
            .Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*belongs inside Breadcrumbs*");
    }
}
