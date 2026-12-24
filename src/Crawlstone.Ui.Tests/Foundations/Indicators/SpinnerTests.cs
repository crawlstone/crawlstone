using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Foundations.Indicators;
using Crawlstone.Ui.Tests.Foundations.Support;

namespace Crawlstone.Ui.Tests.Foundations.Indicators;

public class SpinnerTests : FoundationsTestBase
{
    [Fact]
    public void Renders_A_Status_That_Says_Loading()
    {
        // Act
        var cut = Render<Spinner>();

        // Assert
        cut.Find(".spinner").GetAttribute("role").Should().Be("status");
        cut.Find(".spinner .sr-only").TextContent.Should().Be("Loading");
        cut.Find("svg").GetAttribute("data-icon").Should().Be("loader-circle");
    }

    [Fact]
    public void Given_A_Label_It_Names_What_Is_Loading()
    {
        // Act
        var cut = Render<Spinner>(parameters => parameters.Add(spinner => spinner.Label, Foundations.ProgressLabel));

        // Assert
        cut.Find(".spinner .sr-only").TextContent.Should().Be(Foundations.ProgressLabel);
    }

    [Fact]
    public void Given_Decorative_It_Is_Hidden_And_Silent()
    {
        // Act
        var cut = Render<Spinner>(parameters => parameters.Add(spinner => spinner.Decorative, true));

        // Assert
        cut.Find(".spinner").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find(".spinner").HasAttribute("role").Should().BeFalse();
        cut.FindAll(".sr-only").Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Size_It_Sizes_The_Circle()
    {
        // Act
        var cut = Render<Spinner>(parameters => parameters.Add(spinner => spinner.Size, IconSize.Large));

        // Assert
        cut.Find("svg").GetAttribute("data-size").Should().Be("large");
    }
}
