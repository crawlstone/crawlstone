using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Tests.Components.Ui.Overlays.Support;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class CommandGroupTests : OverlaysTestBase
{
    [Fact]
    public void Renders_Its_Heading_Naming_A_Group_Of_Its_Commands()
    {
        // Act
        var cut = RenderPalette(CommandGroupOf(Overlays.GroupHeading, Overlays.PaletteCommands));

        // Assert
        cut.Find(".command-group-heading").TextContent.Should().Be(Overlays.GroupHeading);
        cut.Find(".command-group-heading").GetAttribute("aria-hidden").Should().Be("true");

        cut.Find(".command-group").GetAttribute("role").Should().Be("presentation");
        cut.Find("[role=group]").GetAttribute("aria-labelledby").Should().Be(cut.Find(".command-group-heading").Id);
        cut.FindAll("[role=group] > [role=option]").Should().HaveCount(Overlays.PaletteCommands.Count);
    }

    [Fact]
    public void Given_Commands_That_Match_It_Shows()
    {
        // Act
        var cut = RenderPalette(CommandGroupOf(Overlays.GroupHeading, Overlays.PaletteCommands));

        // Assert
        cut.Find(".command-group").HasAttribute("hidden").Should().BeFalse();
    }

    [Fact]
    public async Task Given_None_Of_Its_Commands_Matches_It_Hides()
    {
        // Arrange
        var cut = RenderPalette(CommandGroupOf(Overlays.GroupHeading, Overlays.PaletteCommands));

        // Act
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Assert
        cut.Find(".command-group").HasAttribute("hidden").Should().BeTrue();
    }

    [Fact]
    public void Given_Groups_Among_Loose_Commands_And_An_Empty_Group_Each_Is_Named_By_Its_Own_Heading()
    {
        // Arrange
        var texts = Overlays.ManyEntryTexts;
        var headings = Overlays.Headings;

        // Act
        var cut = RenderPalette(
        [
            new CommandGroup(headings[0], [new CommandItem(texts[0]), new CommandItem(texts[1])]),
            new CommandItem(texts[2]),
            new CommandGroup(headings[1], []),
            new CommandGroup(headings[2], [new CommandItem(texts[3])]),
            new CommandItem(texts[4])
        ]);

        // Assert
        cut.FindAll(".command-group-heading").Select(heading => heading.Id).Should().OnlyHaveUniqueItems();

        cut
            .FindAll("[role=group]")
            .Select(group => cut.Find($"#{group.GetAttribute("aria-labelledby")}").TextContent.Trim())
            .Should()
            .Equal(headings);
    }
}
