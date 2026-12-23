using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Components.Ui.Forms;
using Crawlstone.Tests.Components.Ui.Forms.Support;

namespace Crawlstone.Tests.Components.Ui.Forms;

public class SwitchTests : FormsTestBase
{
    [Fact]
    public void Renders_A_Switch_That_Is_Off()
    {
        // Act
        var cut = Render<Switch>();

        // Assert
        cut.Find("button").GetAttribute("type").Should().Be("button");
        cut.Find("button").GetAttribute("role").Should().Be("switch");
        cut.Find("button").GetAttribute("aria-checked").Should().Be("false");
        cut.Find("button").Id.Should().NotBeNullOrEmpty();
        cut.Find("button").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button").HasAttribute("aria-invalid").Should().BeFalse();
    }

    [Fact]
    public void Given_Checked_It_Is_On()
    {
        // Act
        var cut = Render<Switch>(parameters => parameters.Add(toggle => toggle.Checked, true));

        // Assert
        cut.Find("button").GetAttribute("aria-checked").Should().Be("true");
    }

    [Theory]
    [InlineData(false, true, "true")]
    [InlineData(true, false, "false")]
    public async Task Given_A_Click_It_Toggles_And_Raises_CheckedChanged(bool before, bool after, string state)
    {
        // Arrange
        var changes = new List<bool>();

        var cut = Render<Switch>(parameters => parameters
            .Add(toggle => toggle.Checked, before)
            .Add(toggle => toggle.CheckedChanged, value => changes.Add(value)));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        changes.Should().Equal(after);
        cut.Find("button").GetAttribute("aria-checked").Should().Be(state);
    }

    [Fact]
    public void Given_Disabled_It_Is_Disabled()
    {
        // Act
        var cut = Render<Switch>(parameters => parameters.Add(toggle => toggle.Disabled, true));

        // Assert
        cut.Find("button").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_Invalid_It_Is_Marked_Invalid()
    {
        // Act
        var cut = Render<Switch>(parameters => parameters.Add(toggle => toggle.Invalid, true));

        // Assert
        cut.Find("button").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public void Given_Child_Content_It_Is_The_Label_In_Both_States()
    {
        // Arrange
        var cut = Render<Switch>(parameters => parameters.AddChildContent(Forms.ChoiceLabel));
        var labelWhenOff = cut.Find("label").TextContent;

        // Act
        cut.Render(parameters => parameters.Add(toggle => toggle.Checked, true));

        // Assert
        labelWhenOff.Should().Be(Forms.ChoiceLabel);
        cut.Find("label").TextContent.Should().Be(Forms.ChoiceLabel);
        cut.Find("label").GetAttribute("for").Should().Be(cut.Find("button").Id);
    }

    [Fact]
    public void Given_A_Field_It_Takes_The_Fields_Id_Description_And_State()
    {
        // Act
        var cut = Render<Switch>(parameters => parameters.AddCascadingValue(MarkedField()));

        // Assert
        cut.Find("button").Id.Should().Be(Forms.ControlId);
        cut.Find("button").GetAttribute("aria-describedby").Should().Be(Forms.DescriptionId);
        cut.Find("button").GetAttribute("aria-invalid").Should().Be("true");
        cut.Find("button").GetAttribute("aria-required").Should().Be("true");
        cut.Find("button").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_EditContext_A_Click_Changes_The_Field()
    {
        // Arrange
        var form = new LetterForm();
        var editContext = new EditContext(form);

        var cut = Render<Switch>(parameters => parameters
            .AddCascadingValue(editContext)
            .Add(toggle => toggle.CheckedExpression, () => form.Color));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        editContext.IsModified().Should().BeTrue();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_The_Class_Lands_On_The_Wrapper_The_Attributes_On_The_Switch()
    {
        // Act
        var cut = Render<Switch>(parameters => parameters
            .Add(toggle => toggle.Class, Forms.ClassName)
            .AddUnmatched("aria-label", Forms.ChoiceLabel));

        // Assert
        cut.Find(".switch").ClassList.Should().Equal("switch", Forms.ClassName);
        cut.Find("button").GetAttribute("aria-label").Should().Be(Forms.ChoiceLabel);
    }
}
