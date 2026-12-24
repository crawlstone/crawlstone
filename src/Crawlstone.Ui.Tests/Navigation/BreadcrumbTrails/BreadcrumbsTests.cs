using Crawlstone.Ui.Navigation.BreadcrumbTrails;
using Crawlstone.Ui.Tests.Navigation.Support;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Tests.Navigation.BreadcrumbTrails;

public class BreadcrumbsTests : NavigationTestBase
{
    [Fact]
    public void Renders_A_Landmark_Named_Breadcrumb_Around_An_Ordered_List()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters.WithCrumbs(Navigation.Trail));

        // Assert
        cut.Find("nav").GetAttribute("aria-label").Should().Be("Breadcrumb");

        cut.FindAll("nav > ol > li").Should().HaveCount(Navigation.Trail.Count);
    }

    [Fact]
    public void Given_A_Label_It_Names_The_Landmark()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters
            .Add(trail => trail.Label, Navigation.TrailLabel)
            .WithCrumbs(Navigation.Trail));

        // Assert
        cut.Find("nav").GetAttribute("aria-label").Should().Be(Navigation.TrailLabel);
    }

    [Fact]
    public void Given_Three_Items_Every_Item_But_The_Last_Links_To_Its_Page()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters.WithCrumbs(Navigation.Trail));

        // Assert
        cut.Links().Should().Equal(Navigation.Trail[0].Link, Navigation.Trail[1].Link);
    }

    [Fact]
    public void Given_Three_Items_The_Last_Is_The_Current_Page_As_Text()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters.WithCrumbs(Navigation.Trail));

        // Assert
        cut.CurrentPage().TagName.Should().Be("SPAN");
        cut.CurrentPage().TextContent.Trim().Should().Be(Navigation.Trail[2].Text);

        cut.Crumbs()[2].QuerySelector("a").Should().BeNull();
    }

    [Fact]
    public void Given_Three_Items_A_Hidden_Chevron_Separates_Each_Pair()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters.WithCrumbs(Navigation.Trail));

        // Assert
        cut.Crumbs()[0].QuerySelector("svg").Should().BeNull();
        cut.Crumbs()[1].FirstElementChild!.GetAttribute("data-icon").Should().Be("chevron-right");
        cut.Crumbs()[1].FirstElementChild!.GetAttribute("aria-hidden").Should().Be("true");
        cut.Crumbs()[2].FirstElementChild!.GetAttribute("data-icon").Should().Be("chevron-right");
        cut.Crumbs()[2].FirstElementChild!.GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public void Given_One_Item_It_Is_The_Current_Page_Without_A_Separator()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters.WithCrumbs(Navigation.Trail[0]));

        // Assert
        cut.CurrentPage().TextContent.Trim().Should().Be(Navigation.Trail[0].Text);

        cut.FindAll("a").Should().BeEmpty();
        cut.FindAll("svg").Should().BeEmpty();
    }

    [Fact]
    public void Given_An_Item_Appended_The_Former_Current_Page_Becomes_A_Link()
    {
        // Arrange
        var cut = Render<Breadcrumbs>(parameters => parameters.WithCrumbs(Navigation.Trail[0], Navigation.Trail[1]));

        // Act
        cut.Render(parameters => parameters.WithCrumbs(Navigation.Trail));

        // Assert
        cut.Links().Should().Equal(Navigation.Trail[0].Link, Navigation.Trail[1].Link);

        cut.CurrentPage().TextContent.Trim().Should().Be(Navigation.Trail[2].Text);
    }

    [Fact]
    public void Given_Long_Labels_Every_Label_Is_Rendered_Whole_For_The_Styles_To_Shorten()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters.WithCrumbs(Navigation.LongTrail));

        // Assert
        cut.CrumbTexts().Should().Equal(Navigation.LongTrail.Select(crumb => crumb.Text));
    }

    [Fact]
    public void Given_An_Item_Shown_Later_Between_Others_It_Takes_Its_Place_In_The_Trail()
    {
        // Arrange
        var trail = Navigation.Trail;
        var without = CrumbsAt(trail[0], null, trail[2]);
        var with = CrumbsAt(trail[0], trail[1], trail[2]);
        var cut = Render<Breadcrumbs>(parameters => parameters.Add(crumbs => crumbs.ChildContent, without));

        // Act
        cut.Render(parameters => parameters.Add(crumbs => crumbs.ChildContent, with));

        // Assert
        cut.CrumbTexts().Should().Equal(trail.Select(crumb => crumb.Text));
    }

    [Fact]
    public void Given_An_Item_Without_A_Name_The_Render_Fails()
    {
        // Act
        var render = () => Render<Breadcrumbs>(parameters => parameters
            .AddChildContent<BreadcrumbItem>(item => item.Add(part => part.Href, Navigation.Trail[0].Href)));

        // Assert
        render.Should().Throw<InvalidOperationException>().WithMessage("*needs the page's name*");
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Landmark()
    {
        // Act
        var cut = Render<Breadcrumbs>(parameters => parameters
            .Add(trail => trail.Class, Navigation.ExtraClass)
            .AddUnmatched("data-testid", Navigation.TestId)
            .WithCrumbs(Navigation.Trail));

        // Assert
        cut.Find("nav").ClassList.Should().Equal("breadcrumbs", Navigation.ExtraClass);
        cut.Find("nav").GetAttribute("data-testid").Should().Be(Navigation.TestId);
    }

    private static RenderFragment CrumbsAt(params NavigationCrumb?[] crumbs) =>
        AtPlaces([.. crumbs.Select(CrumbOrNothing)]);

    // An item as markup writes it, or none at its place
    private static RenderFragment? CrumbOrNothing(NavigationCrumb? crumb) =>
        crumb is null
            ? null
            : builder =>
            {
                builder.OpenComponent<BreadcrumbItem>(0);
                builder.AddComponentParameter(1, nameof(BreadcrumbItem.Href), crumb.Href);
                builder.AddComponentParameter(2, nameof(BreadcrumbItem.ChildContent), Text(crumb.Text));
                builder.CloseComponent();
            };
}
