using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Tests.Components.Ui.Foundations.Support;

namespace Crawlstone.Tests.Components.Ui.Foundations;

public class SkeletonTests : FoundationsTestBase
{
    [Fact]
    public void Renders_One_Text_Line_Hidden_From_Screen_Readers()
    {
        // Act
        var cut = Render<Skeleton>();

        // Assert
        cut.Find(".skeleton").GetAttribute("data-shape").Should().Be("text");
        cut.Find(".skeleton").GetAttribute("aria-hidden").Should().Be("true");
        cut.FindAll(".skeleton-line").Should().ContainSingle();
    }

    [Fact]
    public void Given_Several_Lines_It_Renders_That_Many()
    {
        // Act
        var cut = Render<Skeleton>(parameters => parameters.Add(skeleton => skeleton.Lines, 3));

        // Assert
        cut.FindAll(".skeleton-line").Should().HaveCount(3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Given_Fewer_Than_One_Line_It_Still_Renders_One(int lines)
    {
        // Act
        var cut = Render<Skeleton>(parameters => parameters.Add(skeleton => skeleton.Lines, lines));

        // Assert
        cut.FindAll(".skeleton-line").Should().ContainSingle();
    }

    [Fact]
    public void Given_A_Block_It_Fills_Its_Container_Without_Lines()
    {
        // Act
        var cut = Render<Skeleton>(parameters => parameters.Add(skeleton => skeleton.Shape, SkeletonShape.Block));

        // Assert
        cut.Find(".skeleton").GetAttribute("data-shape").Should().Be("block");
        cut.FindAll(".skeleton-line").Should().BeEmpty();
    }
}
