using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Foundations.Indicators;
using Crawlstone.Ui.Tests.Primitives.Support;

namespace Crawlstone.Ui.Tests.Primitives;

public class UiComponentBaseTests : PrimitivesTestBase
{
    [Fact]
    public void Given_A_Misspelled_Parameter_The_Render_Fails_Naming_It()
    {
        // Act & Assert
        FluentActions
            .Invoking(() => Render<Button>(parameters => parameters.AddUnmatched("Varient", "outline")))
            .Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*Button has no parameter 'Varient'*");
    }

    [Fact]
    public void Given_Lowercase_Attributes_They_Land_On_The_Root()
    {
        // Act
        var cut = Render<Skeleton>(parameters => parameters
            .AddUnmatched("aria-keyshortcuts", Foundations.Key)
            .AddUnmatched("title", Foundations.ActionLabel));

        // Assert
        cut.Find(".skeleton").GetAttribute("aria-keyshortcuts").Should().Be(Foundations.Key);
        cut.Find(".skeleton").GetAttribute("title").Should().Be(Foundations.ActionLabel);
    }

    [Fact]
    public void Given_A_Class_It_Follows_The_Components_Own()
    {
        // Act
        var cut = Render<Skeleton>(parameters => parameters.Add(skeleton => skeleton.Class, Foundations.CssClass));

        // Assert
        cut.Find(".skeleton").ClassList.Should().Equal("skeleton", Foundations.CssClass);
    }

    [Fact]
    public void Given_A_Re_Render_Without_A_Class_Only_The_Components_Own_Remains()
    {
        // Arrange
        var cut = Render<Skeleton>(parameters => parameters.Add(skeleton => skeleton.Class, Foundations.CssClass));

        // Act
        cut.Render(parameters => parameters.Add(skeleton => skeleton.Class, null));

        // Assert
        cut.Find(".skeleton").ClassList.Should().Equal("skeleton");
    }
}
