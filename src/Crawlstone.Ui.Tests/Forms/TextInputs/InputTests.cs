using System.Linq.Expressions;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Tests.Forms.Support;
using Microsoft.AspNetCore.Components.Forms;

namespace Crawlstone.Ui.Tests.Forms.TextInputs;

public class InputTests : FormsTestBase
{
    [Fact]
    public void Renders_An_Empty_Text_Input_With_An_Id()
    {
        // Act
        var cut = Render<Input>();

        // Assert
        cut.Find("input").GetAttribute("type").Should().Be("text");
        cut.Find("input").Id.Should().NotBeNullOrEmpty();
        cut.Find("input").HasAttribute("value").Should().BeFalse();
        cut.Find("input").HasAttribute("disabled").Should().BeFalse();
        cut.Find("input").HasAttribute("readonly").Should().BeFalse();
        cut.Find("input").HasAttribute("required").Should().BeFalse();
        cut.Find("input").HasAttribute("aria-invalid").Should().BeFalse();
        cut.Find("input").HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Theory]
    [InlineData(InputType.Text, "text")]
    [InlineData(InputType.Email, "email")]
    [InlineData(InputType.Password, "password")]
    [InlineData(InputType.Search, "search")]
    [InlineData(InputType.Url, "url")]
    [InlineData(InputType.Number, "number")]
    public void Given_A_Type_It_Sets_The_Input_Type(InputType type, string expected)
    {
        // Act
        var cut = Render<Input>(parameters => parameters.Add(input => input.Type, type));

        // Assert
        cut.Find("input").GetAttribute("type").Should().Be(expected);
    }

    [Fact]
    public void Given_A_Value_It_Shows_It()
    {
        // Act
        var cut = Render<Input>(parameters => parameters.Add(input => input.Value, Forms.CompanyName.Default));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be(Forms.CompanyName.Default);
    }

    [Fact]
    public void Given_A_Placeholder_It_Shows_It()
    {
        // Act
        var cut = Render<Input>(parameters => parameters.Add(input => input.Placeholder, Forms.Placeholder));

        // Assert
        cut.Find("input").GetAttribute("placeholder").Should().Be(Forms.Placeholder);
    }

    [Fact]
    public async Task Given_Typing_It_Raises_ValueChanged_With_The_Text_And_Shows_It()
    {
        // Arrange
        var changes = new List<string?>();

        var cut = Render<Input>(parameters => parameters
            .Add(input => input.Value, Forms.CompanyName.Default)
            .Add(input => input.ValueChanged, value => changes.Add(value)));

        // Act
        await cut.Find("input").InputAsync(Forms.CompanyName.Updated);

        // Assert
        changes.Should().Equal(Forms.CompanyName.Updated);
        cut.Find("input").GetAttribute("value").Should().Be(Forms.CompanyName.Updated);
    }

    [Fact]
    public async Task Given_The_Same_Text_It_Raises_No_ValueChanged()
    {
        // Arrange
        var changes = new List<string?>();

        var cut = Render<Input>(parameters => parameters
            .Add(input => input.Value, Forms.CompanyName.Default)
            .Add(input => input.ValueChanged, value => changes.Add(value)));

        // Act
        await cut.Find("input").InputAsync(Forms.CompanyName.Default);

        // Assert
        changes.Should().BeEmpty();
    }

    [Fact]
    public void Given_Disabled_It_Is_Disabled()
    {
        // Act
        var cut = Render<Input>(parameters => parameters.Add(input => input.Disabled, true));

        // Assert
        cut.Find("input").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_ReadOnly_It_Is_Read_Only_But_Enabled()
    {
        // Act
        var cut = Render<Input>(parameters => parameters
            .Add(input => input.Value, Forms.CompanyName.Default)
            .Add(input => input.ReadOnly, true));

        // Assert
        cut.Find("input").HasAttribute("readonly").Should().BeTrue();
        cut.Find("input").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Given_Invalid_It_Is_Marked_Invalid()
    {
        // Act
        var cut = Render<Input>(parameters => parameters.Add(input => input.Invalid, true));

        // Assert
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public void Given_An_Id_Outside_A_Field_It_Takes_It()
    {
        // Act
        var cut = Render<Input>(parameters => parameters.Add(input => input.Id, Forms.OwnControlId));

        // Assert
        cut.Find("input").Id.Should().Be(Forms.OwnControlId);
    }

    [Fact]
    public void Given_A_Field_It_Takes_The_Fields_Id_Description_And_State()
    {
        // Act
        var cut = Render<Input>(parameters => parameters.AddCascadingValue(MarkedField()));

        // Assert
        cut.Find("input").Id.Should().Be(Forms.ControlId);
        cut.Find("input").GetAttribute("aria-describedby").Should().Be(Forms.DescriptionId);
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");
        cut.Find("input").HasAttribute("disabled").Should().BeTrue();
        cut.Find("input").HasAttribute("required").Should().BeTrue();
    }

    [Fact]
    public void Given_A_Field_And_An_Own_Id_The_Fields_Id_Wins()
    {
        // Act
        var cut = Render<Input>(parameters => parameters
            .AddCascadingValue(Field())
            .Add(input => input.Id, Forms.OwnControlId));

        // Assert
        cut.Find("input").Id.Should().Be(Forms.ControlId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_An_EditContext_Typing_Validates_Only_A_Field_That_Is_Wrong(bool invalid)
    {
        // Arrange
        var form = new SampleForm();
        var editContext = new EditContext(form);

        var cut = Render<Input>(parameters => parameters
            .AddCascadingValue(editContext)
            .Add(input => input.Invalid, invalid)
            .Add(input => input.ValueExpression, () => form.Company));

        // Act
        await cut.Find("input").InputAsync(Forms.CompanyName.Default);

        // Assert
        editContext.IsModified().Should().Be(invalid);
    }

    // As a changed cascade does, over a slow line in the middle of the typing
    [Fact]
    public async Task Given_The_Parents_Last_Parameters_Again_What_Was_Typed_Stays()
    {
        // Arrange
        var form = new LetterForm();
        Expression<Func<string?>> expression = () => form.Company;
        var cut = Render<Input>(parameters => parameters
            .Add(input => input.Value, "")
            .Add(input => input.ValueExpression, expression));
        await cut.Find("input").InputAsync(Forms.CompanyName.Default);

        // Act
        cut.Render(parameters => parameters
            .Add(input => input.Value, "")
            .Add(input => input.ValueExpression, expression));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be(Forms.CompanyName.Default);
    }

    [Fact]
    public void Given_A_Parent_That_Takes_The_Value_Back_It_Goes()
    {
        // Arrange
        var form = new LetterForm();
        var cut = Render<Input>(parameters => parameters
            .Add(input => input.Value, Forms.CompanyName.Default)
            .Add(input => input.ValueExpression, () => form.Company));

        // Act
        cut.Render(parameters => parameters
            .Add(input => input.Value, "")
            .Add(input => input.ValueExpression, () => form.Company));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be("");
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Input()
    {
        // Act
        var cut = Render<Input>(parameters => parameters
            .Add(input => input.Class, Forms.ClassName)
            .AddUnmatched("name", Forms.FieldName));

        // Assert
        cut.Find("input").ClassList.Should().Equal("input", Forms.ClassName);
        cut.Find("input").GetAttribute("name").Should().Be(Forms.FieldName);
    }

    [Fact]
    public async Task Given_Focus_Asked_The_Input_Takes_It()
    {
        // Arrange
        var cut = Render<Input>();
        var control = cut.Find("input").ReferenceId;

        // Act
        await cut.InvokeAsync(async () => await cut.Instance.FocusAsync());

        // Assert
        JSInterop.FocusedReferenceId.Should().Be(control);
    }

    [Fact]
    public async Task Given_No_Render_Yet_Focus_Asked_Does_Nothing()
    {
        // Arrange
        var field = new Input();

        // Act & Assert
        await field.Invoking(async unrendered => await unrendered.FocusAsync()).Should().NotThrowAsync();
    }
}
