using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Foundations.Support;

namespace Crawlstone.Tests.Components.Ui.Foundations;

public class IconTests : FoundationsTestBase
{
    public static TheoryData<IconName> Names { get; } = [.. Enum.GetValues<IconName>()];

    [Fact]
    public void Renders_The_Lucide_Glyph_Hidden_From_Screen_Readers()
    {
        // Act
        var cut = Render<Icon>(parameters => parameters.Add(icon => icon.Name, IconName.X));

        // Assert
        cut.Find("svg").GetAttribute("data-icon").Should().Be("x");
        cut.Find("svg").GetAttribute("viewBox").Should().Be("0 0 24 24");
        cut.Find("svg").GetAttribute("stroke").Should().Be("currentColor");
        cut.Find("svg").GetAttribute("aria-hidden").Should().Be("true");
        cut.Find("svg").GetAttribute("focusable").Should().Be("false");
        cut.Find("svg").HasAttribute("role").Should().BeFalse();
        cut.FindAll("svg path").Should().HaveCount(2);
    }

    [Fact]
    public void Given_A_Label_It_Is_An_Image_Named_By_It()
    {
        // Act
        var cut = Render<Icon>(parameters => parameters
            .Add(icon => icon.Name, IconName.CircleExclamationPoint)
            .Add(icon => icon.Label, Foundations.ActionLabel));

        // Assert
        cut.Find("svg").GetAttribute("role").Should().Be("img");
        cut.Find("svg").GetAttribute("aria-label").Should().Be(Foundations.ActionLabel);
        cut.Find("svg").HasAttribute("aria-hidden").Should().BeFalse();
    }

    [Theory]
    [InlineData(IconSize.ExtraSmall, "extra-small")]
    [InlineData(IconSize.Small, "small")]
    [InlineData(IconSize.Medium, "medium")]
    [InlineData(IconSize.Large, "large")]
    public void Given_A_Size_It_Sets_The_Size_Attribute(IconSize size, string expected)
    {
        // Act
        var cut = Render<Icon>(parameters => parameters
            .Add(icon => icon.Name, IconName.Inbox)
            .Add(icon => icon.Size, size));

        // Assert
        cut.Find("svg").GetAttribute("data-size").Should().Be(expected);
    }

    [Fact]
    public void Given_No_Size_Or_Tone_It_Takes_Both_From_Its_Container()
    {
        // Act
        var cut = Render<Icon>(parameters => parameters.Add(icon => icon.Name, IconName.Inbox));

        // Assert
        cut.Find("svg").HasAttribute("data-size").Should().BeFalse();
        cut.Find("svg").HasAttribute("data-tone").Should().BeFalse();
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
        var cut = Render<Icon>(parameters => parameters
            .Add(icon => icon.Name, IconName.CircleCheck)
            .Add(icon => icon.Tone, tone));

        // Assert
        cut.Find("svg").GetAttribute("data-tone").Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Given_Any_Name_It_Draws_That_Glyph_Under_Its_Lucide_Name(IconName name)
    {
        // Act
        var cut = Render<Icon>(parameters => parameters.Add(icon => icon.Name, name));

        // Assert
        cut.Find("svg").GetAttribute("data-icon").Should().Be(name.DataValue);
        cut.Find("svg").Children.Should().NotBeEmpty();
    }
}
