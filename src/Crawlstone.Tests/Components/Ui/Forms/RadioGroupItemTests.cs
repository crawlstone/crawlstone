using Crawlstone.Components.Ui.Forms;
using Crawlstone.Tests.Components.Ui.Forms.Support;

namespace Crawlstone.Tests.Components.Ui.Forms;

public class RadioGroupItemTests : FormsTestBase
{
    [Fact]
    public void Renders_A_Native_Radio_Labelled_By_Its_Content()
    {
        // Act
        var cut = RenderPostage(group => group.Add(radios => radios.Value, Forms.Postage.Default));

        // Assert
        cut.Radio(Forms.Postage.Updated.ToString()).GetAttribute("type").Should().Be("radio");
        cut.Radio(Forms.Postage.Updated.ToString()).Id.Should().NotBeNullOrEmpty();
        cut.Radio(Forms.Postage.Updated.ToString()).HasAttribute("checked").Should().BeFalse();
        cut.Radio(Forms.Postage.Updated.ToString()).HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Given_Disabled_Only_That_Item_Is_Disabled()
    {
        // Act
        var cut = Render<RadioGroup<Postage>>(group => group
            .Add(radios => radios.Value, Forms.Postage.Default)
            .AddChildContent<RadioGroupItem<Postage>>(item => item
                .Add(radio => radio.Value, Forms.Postage.Default)
                .AddChildContent(Forms.Postage.Default.ToString()))
            .AddChildContent<RadioGroupItem<Postage>>(item => item
                .Add(radio => radio.Value, Forms.Postage.Updated)
                .Add(radio => radio.Disabled, true)
                .AddChildContent(Forms.Postage.Updated.ToString())));

        // Assert
        cut.Radio(Forms.Postage.Updated.ToString()).HasAttribute("disabled").Should().BeTrue();
        cut.Radio(Forms.Postage.Default.ToString()).HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Given_No_Group_It_Throws()
    {
        // Act & Assert
        var render = () => Render<RadioGroupItem<Postage>>(item => item
            .Add(radio => radio.Value, Forms.Postage.Default));

        render.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_The_Class_Lands_On_The_Wrapper_The_Attributes_On_The_Radio()
    {
        // Act
        var cut = Render<RadioGroup<Postage>>(group => group
            .AddChildContent<RadioGroupItem<Postage>>(item => item
                .Add(radio => radio.Value, Forms.Postage.Default)
                .Add(radio => radio.Class, Forms.ClassName)
                .AddUnmatched("aria-describedby", Forms.DescriptionId)
                .AddChildContent(Forms.Postage.Default.ToString())));

        // Assert
        cut.Find(".radio-item").ClassList.Should().Equal("radio-item", Forms.ClassName);
        cut.Find("input[type=radio]").GetAttribute("aria-describedby").Should().Be(Forms.DescriptionId);
    }
}
