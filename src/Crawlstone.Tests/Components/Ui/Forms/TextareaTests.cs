using Microsoft.AspNetCore.Components.Forms;
using Crawlstone.Components.Ui.Forms;
using Crawlstone.Tests.Components.Ui.Forms.Support;

namespace Crawlstone.Tests.Components.Ui.Forms;

public class TextareaTests : FormsTestBase
{
    [Fact]
    public void Renders_An_Empty_Textarea_With_An_Id()
    {
        // Act
        var cut = Render<Textarea>();

        // Assert
        cut.Find("textarea").Id.Should().NotBeNullOrEmpty();
        cut.Find("textarea").HasAttribute("value").Should().BeFalse();
        cut.Find("textarea").HasAttribute("rows").Should().BeFalse();
        cut.Find("textarea").HasAttribute("style").Should().BeFalse();
        cut.Find("textarea").HasAttribute("disabled").Should().BeFalse();
        cut.Find("textarea").HasAttribute("aria-invalid").Should().BeFalse();
    }

    [Fact]
    public void Given_A_Value_It_Shows_It()
    {
        // Act
        var cut = Render<Textarea>(parameters => parameters.Add(textarea => textarea.Value, Forms.Note));

        // Assert
        cut.Find("textarea").GetAttribute("value").Should().Be(Forms.Note);
    }

    [Fact]
    public void Given_A_Placeholder_It_Shows_It()
    {
        // Act
        var cut = Render<Textarea>(parameters => parameters.Add(textarea => textarea.Placeholder, Forms.Placeholder));

        // Assert
        cut.Find("textarea").GetAttribute("placeholder").Should().Be(Forms.Placeholder);
    }

    [Fact]
    public void Given_Rows_They_Set_The_Rows_And_The_Minimum_Height()
    {
        // Act
        var cut = Render<Textarea>(parameters => parameters.Add(textarea => textarea.Rows, Forms.Rows));

        // Assert
        cut.Find("textarea").GetAttribute("rows").Should().Be($"{Forms.Rows}");
        cut.Find("textarea").GetAttribute("style").Should().Be($"--textarea-rows: {Forms.Rows}");
    }

    [Fact]
    public async Task Given_Typing_It_Raises_ValueChanged_With_The_Text_And_Shows_It()
    {
        // Arrange
        var changes = new List<string?>();

        var cut = Render<Textarea>(parameters => parameters
            .Add(textarea => textarea.ValueChanged, value => changes.Add(value)));

        // Act
        await cut.Find("textarea").InputAsync(Forms.Note);

        // Assert
        changes.Should().Equal(Forms.Note);
        cut.Find("textarea").GetAttribute("value").Should().Be(Forms.Note);
    }

    [Fact]
    public async Task Given_The_Same_Text_It_Raises_No_ValueChanged()
    {
        // Arrange
        var changes = new List<string?>();

        var cut = Render<Textarea>(parameters => parameters
            .Add(textarea => textarea.Value, Forms.Note)
            .Add(textarea => textarea.ValueChanged, value => changes.Add(value)));

        // Act
        await cut.Find("textarea").InputAsync(Forms.Note);

        // Assert
        changes.Should().BeEmpty();
    }

    [Fact]
    public void Given_Disabled_It_Is_Disabled()
    {
        // Act
        var cut = Render<Textarea>(parameters => parameters.Add(textarea => textarea.Disabled, true));

        // Assert
        cut.Find("textarea").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_ReadOnly_It_Is_Read_Only_But_Enabled()
    {
        // Act
        var cut = Render<Textarea>(parameters => parameters
            .Add(textarea => textarea.Value, Forms.Note)
            .Add(textarea => textarea.ReadOnly, true));

        // Assert
        cut.Find("textarea").HasAttribute("readonly").Should().BeTrue();
        cut.Find("textarea").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Given_Invalid_It_Is_Marked_Invalid()
    {
        // Act
        var cut = Render<Textarea>(parameters => parameters.Add(textarea => textarea.Invalid, true));

        // Assert
        cut.Find("textarea").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public void Given_A_Field_It_Takes_The_Fields_Id_Description_And_State()
    {
        // Act
        var cut = Render<Textarea>(parameters => parameters.AddCascadingValue(MarkedField()));

        // Assert
        cut.Find("textarea").Id.Should().Be(Forms.ControlId);
        cut.Find("textarea").GetAttribute("aria-describedby").Should().Be(Forms.DescriptionId);
        cut.Find("textarea").GetAttribute("aria-invalid").Should().Be("true");
        cut.Find("textarea").HasAttribute("disabled").Should().BeTrue();
        cut.Find("textarea").HasAttribute("required").Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_EditContext_The_Field_Changes_Once_The_Edit_Is_Committed()
    {
        // Arrange
        var form = new LetterForm();
        var editContext = new EditContext(form);

        var cut = Render<Textarea>(parameters => parameters
            .AddCascadingValue(editContext)
            .Add(textarea => textarea.ValueExpression, () => form.Note));

        // Act
        await cut.Find("textarea").InputAsync(Forms.Note);
        var modifiedWhileTyping = editContext.IsModified();

        await cut.Find("textarea").ChangeAsync(Forms.Note);

        // Assert
        modifiedWhileTyping.Should().BeFalse();
        editContext.IsModified().Should().BeTrue();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Textarea()
    {
        // Act
        var cut = Render<Textarea>(parameters => parameters
            .Add(textarea => textarea.Class, Forms.ClassName)
            .AddUnmatched("name", Forms.FieldName));

        // Assert
        cut.Find("textarea").ClassList.Should().Equal("textarea", Forms.ClassName);
        cut.Find("textarea").GetAttribute("name").Should().Be(Forms.FieldName);
    }

    [Fact]
    public async Task Given_Focus_Asked_The_Textarea_Takes_It()
    {
        // Arrange
        var cut = Render<Textarea>();
        var control = cut.Find("textarea").ReferenceId;

        // Act
        await cut.InvokeAsync(async () => await cut.Instance.FocusAsync());

        // Assert
        JSInterop.FocusedReferenceId.Should().Be(control);
    }

    [Fact]
    public async Task Given_No_Render_Yet_Focus_Asked_Does_Nothing()
    {
        // Arrange
        var field = new Textarea();

        // Act & Assert
        await field.Invoking(async unrendered => await unrendered.FocusAsync()).Should().NotThrowAsync();
    }
}
