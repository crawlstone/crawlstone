using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Foundations.Support;

namespace Crawlstone.Tests.Components.Ui.Foundations;

public class StatusDotTests : FoundationsTestBase
{
    [Fact]
    public void Given_Text_The_Text_Names_The_State_And_The_Dot_Is_Hidden()
    {
        // Act
        var cut = Render<StatusDot>(parameters => parameters
            .Add(dot => dot.Tone, Tone.Success)
            .AddChildContent(Foundations.StateName));

        // Assert
        cut.Find(".status-dot").TextContent.Trim().Should().Be(Foundations.StateName);
        cut.Find(".status-dot").HasAttribute("role").Should().BeFalse();
        cut.Find(".status-dot").HasAttribute("aria-hidden").Should().BeFalse();

        cut.Find(".status-dot-mark").GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public void Given_Only_A_Label_It_Is_An_Image_Named_By_It()
    {
        // Act
        var cut = Render<StatusDot>(parameters => parameters
            .Add(dot => dot.Tone, Tone.Signal)
            .Add(dot => dot.Label, Foundations.StateName));

        // Assert
        cut.Find(".status-dot").GetAttribute("role").Should().Be("img");
        cut.Find(".status-dot").GetAttribute("aria-label").Should().Be(Foundations.StateName);
    }

    [Fact]
    public void Given_Neither_Text_Nor_Label_It_Is_Hidden()
    {
        // Act
        var cut = Render<StatusDot>();

        // Assert
        cut.Find(".status-dot").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find(".status-dot").HasAttribute("role").Should().BeFalse();
    }

    [Theory]
    [InlineData(Tone.Neutral, "neutral")]
    [InlineData(Tone.Info, "info")]
    [InlineData(Tone.Success, "success")]
    [InlineData(Tone.Warning, "warning")]
    [InlineData(Tone.Danger, "danger")]
    [InlineData(Tone.Signal, "signal")]
    public void Given_A_Tone_It_Sets_The_Tone_Attribute(Tone tone, string expected)
    {
        // Act
        var cut = Render<StatusDot>(parameters => parameters.Add(dot => dot.Tone, tone));

        // Assert
        cut.Find(".status-dot").GetAttribute("data-tone").Should().Be(expected);
    }

    [Fact]
    public void Given_Pulse_It_Marks_The_Dot_Live()
    {
        // Act
        var cut = Render<StatusDot>(parameters => parameters.Add(dot => dot.Pulse, true));

        // Assert
        cut.Find(".status-dot").GetAttribute("data-pulse").Should().Be("true");
    }

    [Fact]
    public void Renders_Neutral_And_Still_By_Default()
    {
        // Act
        var cut = Render<StatusDot>(parameters => parameters.AddChildContent(Foundations.StateName));

        // Assert
        cut.Find(".status-dot").GetAttribute("data-tone").Should().Be("neutral");
        cut.Find(".status-dot").HasAttribute("data-pulse").Should().BeFalse();
    }
}
