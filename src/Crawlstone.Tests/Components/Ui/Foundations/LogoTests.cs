using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Tests.Components.Ui.Foundations.Support;

namespace Crawlstone.Tests.Components.Ui.Foundations;

public class LogoTests : FoundationsTestBase
{
    [Fact]
    public void Renders_The_Wordmark_As_An_Image_Named_Weboost()
    {
        // Act
        var cut = Render<Logo>();

        // Assert
        cut.Find("svg").GetAttribute("role").Should().Be("img");
        cut.Find("svg").GetAttribute("aria-label").Should().Be("weboost");
        cut.Find("svg").GetAttribute("data-kind").Should().Be("wordmark");
        cut.Find("svg").GetAttribute("data-size").Should().Be("default");
        cut.Find("svg").GetAttribute("viewBox").Should().Be("0 0 460 100");
        cut.Find("text").TextContent.Should().Be("weboost");
    }

    [Theory]
    [InlineData(LogoKind.Wordmark, "0 0 460 100")]
    [InlineData(LogoKind.Icon, "0 0 64 64")]
    [InlineData(LogoKind.Stacked, "0 0 360 356")]
    public void Given_A_Kind_It_Draws_That_Mark(LogoKind kind, string viewBox)
    {
        // Act
        var cut = Render<Logo>(parameters => parameters.Add(logo => logo.Kind, kind));

        // Assert
        cut.Find("svg").GetAttribute("viewBox").Should().Be(viewBox);
    }

    [Fact]
    public void Given_The_Icon_No_Wordmark_Stands_Beside_It()
    {
        // Act
        var cut = Render<Logo>(parameters => parameters.Add(logo => logo.Kind, LogoKind.Icon));

        // Assert
        cut.FindAll("text").Should().BeEmpty();
        cut.FindAll(".logo-stroke").Should().ContainSingle();
    }

    [Theory]
    [InlineData(LogoSize.Small, "small")]
    [InlineData(LogoSize.Default, "default")]
    [InlineData(LogoSize.Large, "large")]
    public void Given_A_Size_It_Sets_The_Size_Attribute(LogoSize size, string expected)
    {
        // Act
        var cut = Render<Logo>(parameters => parameters.Add(logo => logo.Size, size));

        // Assert
        cut.Find("svg").GetAttribute("data-size").Should().Be(expected);
    }

    [Theory]
    [InlineData(LogoKind.Wordmark)]
    [InlineData(LogoKind.Icon)]
    [InlineData(LogoKind.Stacked)]
    public void Given_Any_Kind_It_Paints_With_Tokens_Only(LogoKind kind)
    {
        // Act
        var cut = Render<Logo>(parameters => parameters.Add(logo => logo.Kind, kind));

        // Assert
        cut.Markup.Should().NotContain("#");
        cut.FindAll(".logo-signal").Should().ContainSingle();
    }

    [Fact]
    public void Given_Decorative_It_Is_Hidden()
    {
        // Act
        var cut = Render<Logo>(parameters => parameters.Add(logo => logo.Decorative, true));

        // Assert
        cut.Find("svg").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find("svg").HasAttribute("role").Should().BeFalse();
        cut.Find("svg").HasAttribute("aria-label").Should().BeFalse();
    }
}
