using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Overlays;
using Crawlstone.Ui.Primitives.Keyboard;
using Crawlstone.Ui.Primitives.Pointer;
using Crawlstone.Ui.Tests.Forms.Support;
using Crawlstone.Ui.Tests.Testing.Extensions;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Tests.Forms.Selects;

public class SelectTests : FormsTestBase
{
    private IRenderedComponent<Select<District>> RenderDistricts(
        Action<ComponentParameterCollectionBuilder<Select<District>>>? parameters = null)
    {
        return Render<Select<District>>(select =>
        {
            select
                .Add(control => control.Items, Forms.Districts)
                .Add(control => control.ItemText, district => district.Name);
            parameters?.Invoke(select);
        });
    }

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
    public void Renders_A_Closed_Trigger_That_Controls_Its_List()
    {
        // Act
        var cut = RenderDistricts();

        // Assert
        cut.Trigger().GetAttribute("type").Should().Be("button");
        cut.Trigger().GetAttribute("aria-haspopup").Should().Be("listbox");
        cut.Trigger().GetAttribute("aria-controls").Should().Be(cut.Find("[role=listbox]").Id);
        cut.Trigger().HasAttribute("aria-activedescendant").Should().BeFalse();
        cut.IsOpen.Should().BeFalse();

        cut.Find(".select-content").GetAttribute("popover").Should().Be("manual");
        cut.Find(".select > svg").GetAttribute("data-icon").Should().Be("chevrons-up-down");
    }

    [Fact]
    public void Given_A_Placeholder_And_No_Value_The_Trigger_Shows_It_And_No_Option_Does()
    {
        // Act
        var cut = RenderDistricts(select => select.Add(control => control.Placeholder, Forms.DistrictPlaceholder));

        // Assert
        cut.Trigger().TextContent.Trim().Should().Be(Forms.DistrictPlaceholder);
        cut.Trigger().GetAttribute("data-placeholder").Should().Be("true");
        cut.OptionTexts().Should().NotContain(Forms.DistrictPlaceholder);
        cut.SelectedOptions().Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Value_The_Trigger_Shows_That_Item_And_Its_Option_Is_Selected()
    {
        // Act
        var cut = RenderDistricts(select => select
            .Add(control => control.Placeholder, Forms.DistrictPlaceholder)
            .Add(control => control.Value, Forms.District.Default));

        // Assert
        cut.Trigger().TextContent.Trim().Should().Be(Forms.District.Default.Name);
        cut.Trigger().HasAttribute("data-placeholder").Should().BeFalse();
        cut.SelectedOptions().Should().Equal(Forms.District.Default.Name);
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
        cut.Trigger().TextContent.Trim().Should().Be(Forms.District.Updated.Name);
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
        cut.Trigger().TextContent.Trim().Should().Be(Forms.District.Updated.Name);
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

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    [InlineData("ArrowDown")]
    public async Task Given_A_Value_An_Opening_Key_Opens_The_List_On_It(string key)
    {
        // Arrange
        var overlay = JSInterop.SetupModule(OverlayModule.ModulePath);
        var cut = RenderDistricts(select => select.Add(control => control.Value, Forms.District.Default));

        // Act
        await cut.PressAsync(key);

        // Assert
        cut.IsOpen.Should().BeTrue();
        cut.ActiveOption().Should().Be(Forms.District.Default.Name);
        overlay.VerifyInvoke("showPopover");
    }

    [Theory]
    [InlineData("ArrowUp", 0)]
    [InlineData("Home", 0)]
    [InlineData("End", 22)]
    public async Task Given_A_Closed_List_The_Key_Opens_It_On_One_End(string key, int index)
    {
        // Arrange
        var cut = RenderDistricts(select => select.Add(control => control.Value, Forms.District.Default));

        // Act
        await cut.PressAsync(key);

        // Assert
        cut.ActiveOption().Should().Be(Forms.Districts[index].Name);
    }

    [Theory]
    [InlineData("ArrowDown", 1)]
    [InlineData("ArrowUp", 22)]
    [InlineData("End", 22)]
    [InlineData("Home", 0)]
    public async Task Given_An_Open_List_A_Key_Moves_The_Active_Option(string key, int index)
    {
        // Arrange
        var cut = RenderDistricts();

        await cut.PressAsync("Enter");

        // Act
        await cut.PressAsync(key);

        // Assert
        cut.ActiveOption().Should().Be(Forms.Districts[index].Name);
    }

    [Theory]
    [InlineData("Enter", false)]
    [InlineData(" ", false)]
    [InlineData("Tab", false)]
    [InlineData("ArrowUp", true)]
    public async Task Given_An_Open_List_A_Choosing_Key_Takes_The_Active_Option(string key, bool alt)
    {
        // Arrange
        var changes = new List<District>();
        var cut = RenderDistricts(select => select.Add(control => control.ValueChanged, changes.Add));

        await cut.PressAsync("Enter");
        await cut.PressAsync("ArrowDown");

        // Act
        await cut.PressAsync(key, alt);

        // Assert
        changes.Should().Equal(Forms.Districts[1]);
        cut.IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task Given_An_Open_List_Escape_Closes_It_And_Keeps_The_Value()
    {
        // Arrange
        var changes = new List<District>();

        var cut = RenderDistricts(select => select
            .Add(control => control.Value, Forms.District.Default)
            .Add(control => control.ValueChanged, changes.Add));

        await cut.PressAsync("Enter");
        await cut.PressAsync("ArrowDown");

        // Act
        await cut.PressAsync("Escape");

        // Assert
        cut.IsOpen.Should().BeFalse();
        cut.Trigger().TextContent.Trim().Should().Be(Forms.District.Default.Name);
        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_An_Open_List_Leaving_It_Closes_It_And_Keeps_The_Value()
    {
        // Arrange
        var changes = new List<District>();
        var cut = RenderDistricts(select => select.Add(control => control.ValueChanged, changes.Add));

        await cut.PressAsync("Enter");

        // Act
        await cut.Trigger().FocusOutAsync(new FocusEventArgs());

        // Assert
        cut.IsOpen.Should().BeFalse();
        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_An_Open_List_A_Second_Click_Closes_It()
    {
        // Arrange
        var cut = RenderDistricts();

        await cut.Trigger().ClickAsync(new MouseEventArgs());

        // Act
        await cut.Trigger().ClickAsync(new MouseEventArgs());

        // Assert
        cut.IsOpen.Should().BeFalse();
    }

    [Theory]
    [InlineData("m", "Margareten")]
    [InlineData("me", "Meidling")]
    [InlineData("mm", "Mariahilf")]
    [InlineData("innere s", "Innere Stadt")]
    public async Task Given_Typed_Letters_The_Option_They_Start_Is_Active(string letters, string name)
    {
        // Arrange
        var cut = RenderDistricts();

        // Act
        foreach (var letter in letters) await cut.PressAsync(letter.ToString());

        // Assert
        cut.IsOpen.Should().BeTrue();
        cut.ActiveOption().Should().Be(name);
    }

    [Fact]
    public async Task Given_A_Pause_The_Letters_Start_Over()
    {
        // Arrange
        var cut = RenderDistricts();

        await cut.PressAsync("m");

        // Act
        Time.Advance(TimeSpan.FromSeconds(1));
        await cut.PressAsync("h");

        // Assert
        cut.ActiveOption().Should().Be("Hietzing");
    }

    [Fact]
    public async Task Given_A_Modifier_A_Letter_Leaves_The_List_Closed()
    {
        // Arrange
        var cut = RenderDistricts();

        // Act
        await cut.PressAsync("m", alt: true);

        // Assert
        cut.IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task Given_An_Open_List_Escape_Is_Kept_From_A_Dialog_Around_It()
    {
        // Arrange
        var keyboard = JSInterop.SetupModule(PreventedKeys.ModulePath);
        var cut = RenderDistricts();
        var trigger = cut.Trigger().ReferenceId;
        var closed = keyboard.PreventedKeysOn(trigger);

        // Act
        await cut.PressAsync("Enter");

        // Assert
        closed.Should().NotContain("Escape");
        keyboard.PreventedKeysOn(trigger).Should().Contain("Escape");
    }

    [Fact]
    public async Task Given_No_Field_The_Label_Names_The_Trigger_And_The_List()
    {
        // Act
        var cut = RenderDistricts(select => select.Add(control => control.Label, Forms.GroupLabel));

        // Assert
        cut.Trigger().GetAttribute("aria-label").Should().Be(Forms.GroupLabel);
        cut.Find("[role=listbox]").GetAttribute("aria-label").Should().Be(Forms.GroupLabel);
    }

    [Fact]
    public void Given_Disabled_It_Is_Disabled()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.Disabled, true));

        // Assert
        cut.Trigger().HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_Invalid_It_Is_Marked_Invalid()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .Add(select => select.Items, Forms.Districts)
            .Add(select => select.Invalid, true));

        // Assert
        cut.Trigger().GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public void Given_A_Field_It_Takes_The_Fields_Id_Description_And_State()
    {
        // Act
        var cut = Render<Select<District>>(parameters => parameters
            .AddCascadingValue(MarkedField())
            .Add(select => select.Items, Forms.Districts));

        // Assert
        cut.Trigger().Id.Should().Be(Forms.ControlId);
        cut.Trigger().GetAttribute("aria-describedby").Should().Be(Forms.DescriptionId);
        cut.Trigger().GetAttribute("aria-invalid").Should().Be("true");
        cut.Trigger().HasAttribute("disabled").Should().BeTrue();
        cut.Trigger().GetAttribute("aria-required").Should().Be("true");
        cut.Trigger().GetAttribute("aria-labelledby").Should().Be(Forms.LabelId);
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
        var control = cut.Trigger().ReferenceId;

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
        cut.Trigger().GetAttribute("name").Should().Be(Forms.FieldName);
    }

    [Fact]
    public async Task Given_The_Pointer_Moves_Over_An_Option_That_Option_Becomes_Active()
    {
        // Arrange
        var pointer = JSInterop.SetupModule(PointerHighlight.ModulePath);
        var cut = RenderDistricts();
        await cut.PressAsync("ArrowDown");

        // Act
        await pointer.Target.PointerOverAsync(2, "mouse");

        // Assert
        cut.ActiveOption().Should().Be(Forms.Districts[2].Name);
        cut.Find("[role=listbox]").GetAttribute("data-navigation").Should().Be("pointer");
    }

    [Fact]
    public async Task Given_The_Wheel_After_The_Arrows_The_List_Stops_Snapping()
    {
        // Arrange
        var pointer = JSInterop.SetupModule(PointerHighlight.ModulePath);
        var cut = RenderDistricts();
        await cut.PressAsync("ArrowDown");

        // Act
        await pointer.Target.WheelAsync();

        // Assert
        cut.Find("[role=listbox]").GetAttribute("data-navigation").Should().Be("pointer");
    }

    [Fact]
    public async Task Given_The_Items_Reorder_Under_The_Active_Option_Enter_Chooses_That_Item()
    {
        // Arrange
        List<District> chosen = [];
        var cut = RenderDistricts(select => select.Add(control => control.ValueChanged, chosen.Add));
        await cut.PressAsync("ArrowDown");
        cut.Render(select => select.Add(control => control.Items, [.. Forms.Districts.Reverse()]));

        // Act
        await cut.PressAsync("Enter");

        // Assert
        chosen.Should().Equal(Forms.Districts[0]);
    }

    [Fact]
    public async Task Given_The_Active_Item_Left_Enter_Chooses_Nothing_And_Closes()
    {
        // Arrange
        List<District> chosen = [];
        var cut = RenderDistricts(select => select.Add(control => control.ValueChanged, chosen.Add));
        await cut.PressAsync("ArrowDown");
        cut.Render(select => select.Add(control => control.Items, [.. Forms.Districts.Skip(1)]));

        // Act
        await cut.PressAsync("Enter");

        // Assert
        chosen.Should().BeEmpty();
        cut.IsOpen.Should().BeFalse();
    }
}
