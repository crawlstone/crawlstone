using Microsoft.AspNetCore.Components.Forms;
using Crawlstone.Components.Ui.Forms;
using Crawlstone.Tests.Components.Ui.Forms.Support;

namespace Crawlstone.Tests.Components.Ui.Forms;

public class RadioGroupTests : FormsTestBase
{
    [Fact]
    public void Renders_A_Radiogroup_Of_Native_Radios_That_Share_One_Name()
    {
        // Act
        var cut = RenderPostage(group => group.Add(radios => radios.Value, Forms.Postage.Default));

        // Assert
        cut.Find(".radio-group").GetAttribute("role").Should().Be("radiogroup");
        cut.FindAll("input[type=radio]").Should().HaveCount(Enum.GetValues<Postage>().Length);
        cut.DistinctRadioNames().Should().ContainSingle();
        cut.DistinctRadioNames()[0].Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Given_A_Value_Only_Its_Item_Is_Checked()
    {
        // Act
        var cut = RenderPostage(group => group.Add(radios => radios.Value, Forms.Postage.Default));

        // Assert
        cut.CheckedLabels().Should().Equal(Forms.Postage.Default.ToString());
    }

    [Fact]
    public void Given_A_New_Value_The_Check_Follows()
    {
        // Arrange
        var cut = RenderPostage(group => group.Add(radios => radios.Value, Forms.Postage.Default));

        // Act
        cut.Render(parameters => parameters.Add(radios => radios.Value, Forms.Postage.Updated));

        // Assert
        cut.CheckedLabels().Should().Equal(Forms.Postage.Updated.ToString());
    }

    [Fact]
    public async Task Given_A_Change_It_Raises_The_Items_Value_And_Moves_The_Check()
    {
        // Arrange
        var changes = new List<Postage>();

        var cut = RenderPostage(group => group
            .Add(radios => radios.Value, Forms.Postage.Default)
            .Add(radios => radios.ValueChanged, postage => changes.Add(postage)));

        // Act
        await cut.ChooseAsync(Forms.Postage.Updated.ToString());

        // Assert
        changes.Should().Equal(Forms.Postage.Updated);
        cut.CheckedLabels().Should().Equal(Forms.Postage.Updated.ToString());
    }

    [Fact]
    public void Given_A_Label_It_Shows_It_And_Names_The_Group_By_It()
    {
        // Act
        var cut = RenderPostage(group => group.Add(radios => radios.Label, Forms.GroupLabel));

        // Assert
        cut.Find(".radio-group-label").TextContent.Should().Be(Forms.GroupLabel);
        cut.Find(".radio-group").GetAttribute("aria-labelledby").Should().Be(cut.Find(".radio-group-label").Id);
    }

    [Fact]
    public void Given_No_Label_And_No_Field_It_Has_No_Labelledby()
    {
        // Act
        var cut = RenderPostage(group => group.Add(radios => radios.Value, Forms.Postage.Default));

        // Assert
        cut.FindAll(".radio-group-label").Should().BeEmpty();
        cut.Find(".radio-group").HasAttribute("aria-labelledby").Should().BeFalse();
    }

    [Theory]
    [InlineData(RadioGroupOrientation.Vertical, "vertical")]
    [InlineData(RadioGroupOrientation.Horizontal, "horizontal")]
    public void Given_An_Orientation_It_Sets_The_Orientation(RadioGroupOrientation orientation, string expected)
    {
        // Act
        var cut = RenderPostage(group => group.Add(radios => radios.Orientation, orientation));

        // Assert
        cut.Find(".radio-group").GetAttribute("aria-orientation").Should().Be(expected);
    }

    [Fact]
    public void Given_Disabled_Every_Item_Is_Disabled()
    {
        // Act
        var cut = RenderPostage(group => group.Add(radios => radios.Disabled, true));

        // Assert
        cut.FindAll("input[type=radio]").Should().OnlyContain(radio => radio.HasAttribute("disabled"));
    }

    [Fact]
    public void Given_Invalid_It_Is_Marked_Invalid()
    {
        // Act
        var cut = RenderPostage(group => group.Add(radios => radios.Invalid, true));

        // Assert
        cut.Find(".radio-group").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public void Given_A_Field_It_Is_Labelled_By_The_Fields_Label_And_Takes_Its_Id_Description_And_State()
    {
        // Act
        var cut = RenderPostage(group => group.AddCascadingValue(MarkedField()));

        // Assert
        cut.Find(".radio-group").Id.Should().Be(Forms.ControlId);
        cut.Find(".radio-group").GetAttribute("aria-labelledby").Should().Be(Forms.LabelId);
        cut.Find(".radio-group").GetAttribute("aria-describedby").Should().Be(Forms.DescriptionId);
        cut.Find(".radio-group").GetAttribute("aria-invalid").Should().Be("true");
        cut.Find(".radio-group").GetAttribute("aria-required").Should().Be("true");
        cut.FindAll("input[type=radio]").Should().OnlyContain(radio => radio.HasAttribute("disabled"));
    }

    [Fact]
    public void Given_A_Field_And_A_Label_The_Own_Label_Names_The_Group()
    {
        // Act
        var cut = RenderPostage(group => group
            .AddCascadingValue(Field())
            .Add(radios => radios.Label, Forms.GroupLabel));

        // Assert
        cut.Find(".radio-group").GetAttribute("aria-labelledby").Should().Be(cut.Find(".radio-group-label").Id);
    }

    [Fact]
    public async Task Given_An_EditContext_A_Change_Changes_The_Field()
    {
        // Arrange
        var form = new LetterForm();
        var editContext = new EditContext(form);

        var cut = RenderPostage(group => group
            .AddCascadingValue(editContext)
            .Add(radios => radios.ValueExpression, () => form.Postage));

        // Act
        await cut.ChooseAsync(Forms.Postage.Updated.ToString());

        // Assert
        editContext.IsModified().Should().BeTrue();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Group()
    {
        // Act
        var cut = RenderPostage(group => group
            .Add(radios => radios.Class, Forms.ClassName)
            .AddUnmatched("aria-label", Forms.GroupLabel));

        // Assert
        cut.Find(".radio-group").ClassList.Should().Equal("radio-group", Forms.ClassName);
        cut.Find(".radio-group").GetAttribute("aria-label").Should().Be(Forms.GroupLabel);
    }
}
