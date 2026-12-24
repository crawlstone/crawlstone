using Crawlstone.Ui.Foundations.Brand;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Tests.Foundations.Support;

namespace Crawlstone.Ui.Tests.Foundations.Brand;

public class LogoTests : FoundationsTestBase
{
    private static readonly string Assets = Path.Combine(Repository.Directory, "src/Crawlstone.Ui/wwwroot");

    [Fact]
    public void Renders_The_Stacked_Logo_As_An_Image_Named_Crawlstone()
    {
        // Act
        var cut = Render<Logo>();

        // Assert
        cut.Find("svg").GetAttribute("role").Should().Be("img");
        cut.Find("svg").GetAttribute("aria-label").Should().Be("Crawlstone");
        cut.Find("svg").GetAttribute("data-kind").Should().Be("stacked");
        cut.Find("svg").GetAttribute("data-size").Should().Be("default");
        cut.Find("svg").GetAttribute("viewBox").Should().Be("0 0 176 93");
        cut.FindAll("image").Should().ContainSingle();
        cut.Find(".logo-text").GetAttribute("d").Should().MatchRegex(@"^(M\d+ \d+h\d+v\d+h-\d+z)+$");
    }

    [Fact]
    public void Given_The_Icon_It_Shows_Ember_Alone_Named_Crawlstone()
    {
        // Act
        var cut = Render<Logo>(parameters => parameters.Add(logo => logo.Kind, LogoKind.Icon));

        // Assert
        cut.Find("img").GetAttribute("alt").Should().Be("Crawlstone");
        cut.Find("img").GetAttribute("data-kind").Should().Be("icon");
        cut.FindAll("svg").Should().BeEmpty();
    }

    [Theory]
    [InlineData(LogoSize.Small, "small", "/_content/Crawlstone.Ui/brand/ember-16.svg")]
    [InlineData(LogoSize.Default, "default", "/_content/Crawlstone.Ui/brand/ember-32.svg")]
    [InlineData(LogoSize.Large, "large", "/_content/Crawlstone.Ui/brand/ember-64.svg")]
    public void Given_A_Size_The_Icon_Takes_The_Drawing_Made_For_It(LogoSize size, string name, string source)
    {
        // Act
        var cut = Render<Logo>(parameters => parameters
            .Add(logo => logo.Kind, LogoKind.Icon)
            .Add(logo => logo.Size, size));

        // Assert
        cut.Find("img").GetAttribute("data-size").Should().Be(name);
        cut.Find("img").GetAttribute("src").Should().Be(source);
        File.Exists(source.Replace("/_content/Crawlstone.Ui", Assets)).Should().BeTrue();
    }

    [Fact]
    public void Given_The_Stacked_Logo_It_Paints_With_Tokens_Only()
    {
        // Act
        var cut = Render<Logo>();

        // Assert
        cut.Markup.Should().NotContain("#");
    }

    [Fact]
    public void Given_A_Decorative_Icon_Its_Name_Is_Empty()
    {
        // Act
        var cut = Render<Logo>(parameters => parameters
            .Add(logo => logo.Kind, LogoKind.Icon)
            .Add(logo => logo.Decorative, true));

        // Assert
        cut.Find("img").GetAttribute("alt").Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Decorative_Stacked_Logo_It_Is_Hidden()
    {
        // Act
        var cut = Render<Logo>(parameters => parameters.Add(logo => logo.Decorative, true));

        // Assert
        cut.Find("svg").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find("svg").HasAttribute("role").Should().BeFalse();
        cut.Find("svg").HasAttribute("aria-label").Should().BeFalse();
    }
}
