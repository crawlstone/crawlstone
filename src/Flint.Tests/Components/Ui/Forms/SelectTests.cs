using Microsoft.AspNetCore.Components.Forms;
using Flint.Components.Ui.Forms;
using Flint.Tests.Components.Ui.Forms.Support;

namespace Flint.Tests.Components.Ui.Forms;

public class SelectTests : FormsTestBase
{
    [Fact]
    public void Given_Many_Items_Every_One_Is_An_Option_With_Its_Text()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.ItemText, district => district.Name));

        // Assert
        cut.OptionTexts().Should().Equal(Forms.Districts.Select(district => district.Name));
    }

    [Fact]
    public void Given_No_Item_Text_An_Item_Shows_Its_String()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters.Add(select => select.Items, Forms.Districts));

        // Assert
        cut.OptionTexts()[0].Should().Be(Forms.Districts[0].ToString());
    }

    [Fact]
    public void Renders_A_Native_Select_With_A_Hidden_Chevrons_Icon()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters.Add(select => select.Items, Forms.Districts));

        // Assert
        cut.Find("select").Id.Should().NotBeNullOrEmpty();
        cut.Find(".select > svg").GetAttribute("data-icon").Should().Be("chevrons-up-down");
        cut.Find(".select > svg").GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public void Given_A_Placeholder_And_No_Value_It_Shows_The_Placeholder()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.ItemText, district => district.Name)
            .Add(select => select.Placeholder, Forms.DistrictPlaceholder));

        // Assert
        cut.SelectedOption().TextContent.Should().Be(Forms.DistrictPlaceholder);
        cut.SelectedOption().HasAttribute("disabled").Should().BeTrue();
        cut.Find("select").GetAttribute("data-placeholder").Should().Be("true");
    }

    [Fact]
    public void Given_A_Value_It_Shows_That_Item_And_No_Placeholder()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.ItemText, district => district.Name)
            .Add(select => select.Placeholder, Forms.DistrictPlaceholder)
            .Add(select => select.Value, Forms.District.Default));

        // Assert
        cut.SelectedOption().TextContent.Should().Be(Forms.District.Default.Name);
        cut.OptionTexts().Should().NotContain(Forms.DistrictPlaceholder);
        cut.Find("select").HasAttribute("data-placeholder").Should().BeFalse();
    }

    [Fact]
    public void Given_A_New_Value_The_Selection_Follows()
    {
        // Arrange
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.ItemText, district => district.Name)
            .Add(select => select.Value, Forms.District.Default));

        // Act
        cut.Render(parameters => parameters.Add(select => select.Value, Forms.District.Updated));

        // Assert
        cut.SelectedOption().TextContent.Should().Be(Forms.District.Updated.Name);
    }

    [Fact]
    public async Task Given_A_Change_It_Raises_The_Typed_Item()
    {
        // Arrange
        var changes = new List<District>();

        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.ItemText, district => district.Name)
            .Add(select => select.Value, Forms.District.Default)
            .Add(select => select.ValueChanged, district => changes.Add(district)));

        // Act
        await cut.ChooseAsync(Forms.District.Updated.Name);

        // Assert
        changes.Should().Equal(Forms.District.Updated);
        cut.SelectedOption().TextContent.Should().Be(Forms.District.Updated.Name);
    }

    [Fact]
    public async Task Given_The_Chosen_Item_Again_It_Raises_No_ValueChanged()
    {
        // Arrange
        var changes = new List<District>();

        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.ItemText, district => district.Name)
            .Add(select => select.Value, Forms.District.Default)
            .Add(select => select.ValueChanged, district => changes.Add(district)));

        // Act
        await cut.ChooseAsync(Forms.District.Default.Name);

        // Assert
        changes.Should().BeEmpty();
    }

    [Fact]
    public void Given_Disabled_It_Is_Disabled()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.Disabled, true));

        // Assert
        cut.Find("select").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_Invalid_It_Is_Marked_Invalid()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.Invalid, true));

        // Assert
        cut.Find("select").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public void Given_A_Field_It_Takes_The_Fields_Id_Description_And_State()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .AddCascadingValue(MarkedField())
            .Add(select => select.Items, Forms.Districts));

        // Assert
        cut.Find("select").Id.Should().Be(Forms.ControlId);
        cut.Find("select").GetAttribute("aria-describedby").Should().Be(Forms.DescriptionId);
        cut.Find("select").GetAttribute("aria-invalid").Should().Be("true");
        cut.Find("select").HasAttribute("disabled").Should().BeTrue();
        cut.Find("select").HasAttribute("required").Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_EditContext_A_Change_Changes_The_Field()
    {
        // Arrange
        var form = new LetterForm();
        var editContext = new EditContext(form);

        var cut = Render<Select<District>>(parameters => parameters
            .AddCascadingValue(editContext)
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.ItemText, district => district.Name)
            .Add(select => select.ValueExpression, () => form.District!));

        // Act
        await cut.ChooseAsync(Forms.District.Default.Name);

        // Assert
        editContext.IsModified().Should().BeTrue();
    }

    [Fact]
    public async Task Given_Focus_Asked_The_Select_Takes_It()
    {
        // Arrange
        var cut = Render<Select<District>>(parameters => parameters.Add(select => select.Items, Forms.Districts));
        var control = cut.Find("select").ReferenceId;

        // Act
        await cut.InvokeAsync(async () => await cut.Instance.FocusAsync());

        // Assert
        JSInterop.FocusedReferenceId.Should().Be(control);
    }

    [Fact]
    public async Task Given_No_Render_Yet_Focus_Asked_Does_Nothing()
    {
        // Arrange
        var select = new Select<District>();

        // Act & Assert
        await select.Invoking(async unrendered => await unrendered.FocusAsync()).Should().NotThrowAsync();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_The_Class_Lands_On_The_Wrapper_The_Attributes_On_The_Select()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.Class, Forms.ClassName)
            .AddUnmatched("name", Forms.FieldName));

        // Assert
        cut.Find(".select").ClassList.Should().Equal("select", Forms.ClassName);
        cut.Find("select").GetAttribute("name").Should().Be(Forms.FieldName);
    }
}
