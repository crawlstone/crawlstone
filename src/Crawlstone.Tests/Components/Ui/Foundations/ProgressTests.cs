using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Tests.Components.Ui.Foundations.Support;

namespace Crawlstone.Tests.Components.Ui.Foundations;

public class ProgressTests : FoundationsTestBase
{
    [Fact]
    public void Renders_A_Progressbar_Named_By_Its_Label()
    {
        // Act
        var cut = Render<Progress>(parameters => parameters
            .Add(progress => progress.Label, Foundations.ProgressLabel)
            .Add(progress => progress.Value, 25));

        // Assert
        cut.Find(".progress").GetAttribute("role").Should().Be("progressbar");
        cut.Find(".progress").GetAttribute("aria-label").Should().Be(Foundations.ProgressLabel);
        cut.Find(".progress").GetAttribute("aria-valuemin").Should().Be("0");
        cut.Find(".progress").GetAttribute("aria-valuemax").Should().Be("100");
    }

    [Fact]
    public void Given_A_Value_It_Reports_It_And_Scales_The_Bar_To_Its_Share()
    {
        // Act
        var cut = Render<Progress>(parameters => parameters
            .Add(progress => progress.Label, Foundations.ProgressLabel)
            .Add(progress => progress.Value, 48)
            .Add(progress => progress.Max, 120));

        // Assert
        cut.Find(".progress").GetAttribute("aria-valuenow").Should().Be("48");
        cut.Find(".progress").GetAttribute("aria-valuemax").Should().Be("120");
        cut.Find(".progress").GetAttribute("data-state").Should().Be("loading");
        cut.Find(".progress").GetAttribute("style").Should().Be("--progress: 0.4");
    }

    [Fact]
    public void Given_No_Value_It_Is_Indeterminate()
    {
        // Act
        var cut = Render<Progress>(parameters => parameters.Add(progress => progress.Label, Foundations.ProgressLabel));

        // Assert
        cut.Find(".progress").GetAttribute("data-state").Should().Be("indeterminate");
        cut.Find(".progress").HasAttribute("aria-valuenow").Should().BeFalse();
        cut.Find(".progress").HasAttribute("style").Should().BeFalse();
    }

    [Theory]
    [InlineData(100, "100", "complete")]
    [InlineData(150, "100", "complete")]
    [InlineData(-5, "0", "loading")]
    public void Given_A_Value_Out_Of_Range_It_Reports_The_Nearest_End(double value, string reported, string state)
    {
        // Act
        var cut = Render<Progress>(parameters => parameters
            .Add(progress => progress.Label, Foundations.ProgressLabel)
            .Add(progress => progress.Value, value));

        // Assert
        cut.Find(".progress").GetAttribute("aria-valuenow").Should().Be(reported);
        cut.Find(".progress").GetAttribute("data-state").Should().Be(state);
    }

    [Fact]
    public void Given_A_Value_Text_It_Is_Read_Instead_Of_The_Number()
    {
        // Act
        var cut = Render<Progress>(parameters => parameters
            .Add(progress => progress.Label, Foundations.ProgressLabel)
            .Add(progress => progress.Value, 48)
            .Add(progress => progress.Max, 120)
            .Add(progress => progress.ValueText, Foundations.ProgressText));

        // Assert
        cut.Find(".progress").GetAttribute("aria-valuetext").Should().Be(Foundations.ProgressText);
    }

    [Fact]
    public void Given_A_New_Value_The_Bar_Follows()
    {
        // Arrange
        var cut = Render<Progress>(parameters => parameters
            .Add(progress => progress.Label, Foundations.ProgressLabel)
            .Add(progress => progress.Value, 10));

        // Act
        cut.Render(parameters => parameters.Add(progress => progress.Value, 75));

        // Assert
        cut.Find(".progress").GetAttribute("aria-valuenow").Should().Be("75");
        cut.Find(".progress").GetAttribute("style").Should().Be("--progress: 0.75");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Given_A_Total_Of_Zero_Or_Less_Nothing_Is_Left_So_It_Is_Complete(double max)
    {
        // Act
        var cut = Render<Progress>(parameters => parameters
            .Add(progress => progress.Label, Foundations.ProgressLabel)
            .Add(progress => progress.Value, 5)
            .Add(progress => progress.Max, max));

        // Assert
        cut.Find(".progress").GetAttribute("data-state").Should().Be("complete");
        cut.Find(".progress").GetAttribute("aria-valuemax").Should().Be("0");
        cut.Find(".progress").GetAttribute("aria-valuenow").Should().Be("0");
        cut.Find(".progress").GetAttribute("style").Should().Be("--progress: 1");
    }

    [Fact]
    public void Given_A_Value_That_Is_No_Number_It_Is_Indeterminate()
    {
        // Act
        var cut = Render<Progress>(parameters => parameters
            .Add(progress => progress.Label, Foundations.ProgressLabel)
            .Add(progress => progress.Value, double.NaN));

        // Assert
        cut.Find(".progress").GetAttribute("data-state").Should().Be("indeterminate");
        cut.Find(".progress").HasAttribute("aria-valuenow").Should().BeFalse();
    }
}
