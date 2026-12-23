using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Components.Ui.Forms;
using Crawlstone.Tests.Components.Ui.Forms.Support;

namespace Crawlstone.Tests.Components.Ui.Forms;

public class CheckboxTests : FormsTestBase
{
    [Fact]
    public void Renders_An_Unchecked_Box_As_A_Checkbox_Button()
    {
        // Act
        var cut = Render<Checkbox>();

        // Assert
        cut.Find("button").GetAttribute("type").Should().Be("button");
        cut.Find("button").GetAttribute("role").Should().Be("checkbox");
        cut.Find("button").GetAttribute("aria-checked").Should().Be("false");
        cut.Find("button").Id.Should().NotBeNullOrEmpty();
        cut.Find("button").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button").HasAttribute("aria-invalid").Should().BeFalse();
        cut.Find("button").HasAttribute("aria-required").Should().BeFalse();
        cut.FindAll("button svg").Should().BeEmpty();
    }

    [Fact]
    public void Given_Checked_It_Shows_A_Check()
    {
        // Act
        var cut = Render<Checkbox>(parameters => parameters.Add(checkbox => checkbox.Checked, true));

        // Assert
        cut.Find("button").GetAttribute("aria-checked").Should().Be("true");
        cut.Find("button svg").GetAttribute("data-icon").Should().Be("check");
    }

    [Fact]
    public void Given_Mixed_It_Shows_A_Minus()
    {
        // Act
        var cut = Render<Checkbox>(parameters => parameters.Add(checkbox => checkbox.Checked, null));

        // Assert
        cut.Find("button").GetAttribute("aria-checked").Should().Be("mixed");
        cut.Find("button svg").GetAttribute("data-icon").Should().Be("minus");
    }

    [Theory]
    [InlineData(false, true, "true")]
    [InlineData(true, false, "false")]
    [InlineData(null, true, "true")]
    public async Task Given_A_Click_It_Toggles_And_Raises_CheckedChanged(bool? before, bool after, string state)
    {
        // Arrange
        var changes = new List<bool?>();

        var cut = Render<Checkbox>(parameters => parameters
            .Add(checkbox => checkbox.Checked, before)
            .Add(checkbox => checkbox.CheckedChanged, value => changes.Add(value)));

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
        var cut = Render<Checkbox>(parameters => parameters.Add(checkbox => checkbox.Disabled, true));

        // Assert
        cut.Find("button").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_Invalid_It_Is_Marked_Invalid()
    {
        // Act
        var cut = Render<Checkbox>(parameters => parameters.Add(checkbox => checkbox.Invalid, true));

        // Assert
        cut.Find("button").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public void Given_Child_Content_It_Is_The_Label_Of_The_Box()
    {
        // Act
        var cut = Render<Checkbox>(parameters => parameters.AddChildContent(Forms.ChoiceLabel));

        // Assert
        cut.Find("label").GetAttribute("for").Should().Be(cut.Find("button").Id);
        cut.Find("label").TextContent.Should().Be(Forms.ChoiceLabel);
    }

    [Fact]
    public void Given_No_Child_Content_It_Renders_No_Label()
    {
        // Act
        var cut = Render<Checkbox>();

        // Assert
        cut.FindAll("label").Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Field_It_Takes_The_Fields_Id_Description_And_State()
    {
        // Act
        var cut = Render<Checkbox>(parameters => parameters.AddCascadingValue(MarkedField()));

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

        var cut = Render<Checkbox>(parameters => parameters
            .AddCascadingValue(editContext)
            .Add(checkbox => checkbox.CheckedExpression, () => form.Copy));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        editContext.IsModified().Should().BeTrue();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_The_Class_Lands_On_The_Wrapper_The_Attributes_On_The_Box()
    {
        // Act
        var cut = Render<Checkbox>(parameters => parameters
            .Add(checkbox => checkbox.Class, Forms.ClassName)
            .AddUnmatched("aria-label", Forms.ChoiceLabel));

        // Assert
        cut.Find(".checkbox").ClassList.Should().Equal("checkbox", Forms.ClassName);
        cut.Find("button").GetAttribute("aria-label").Should().Be(Forms.ChoiceLabel);
    }
}
