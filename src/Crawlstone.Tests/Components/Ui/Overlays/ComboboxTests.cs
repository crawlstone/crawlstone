using Crawlstone.Tests.Testing.Extensions;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Tests.Components.Ui.Overlays.Support;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class ComboboxTests : OverlaysTestBase
{
    [Fact]
    public void Renders_A_Closed_Field_That_Controls_Its_List()
    {
        // Act
        var cut = RenderCombobox();

        // Assert
        cut.Find("input").GetAttribute("role").Should().Be("combobox");
        cut.Find("input").GetAttribute("type").Should().Be("text");
        cut.Find("input").GetAttribute("autocomplete").Should().Be("off");
        cut.Find("input").GetAttribute("aria-autocomplete").Should().Be("list");
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("false");
        cut.Find("input").GetAttribute("aria-controls").Should().Be(cut.Find("[role=listbox]").Id);
        cut.Find("input").HasAttribute("aria-activedescendant").Should().BeFalse();

        cut.Find(".combobox").GetAttribute("data-state").Should().Be("closed");
        cut.Find(".combobox-content").GetAttribute("popover").Should().Be("manual");
        Overlay.VerifyNotInvoke("showPopover");
    }

    [Fact]
    public void Given_A_Value_The_Field_Shows_Its_Text()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.Value, Overlays.City.Default));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be(Overlays.City.Default.Name);
    }

    [Fact]
    public void Given_A_Placeholder_It_Shows_It()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.Placeholder, Overlays.Placeholder));

        // Assert
        cut.Find("input").GetAttribute("placeholder").Should().Be(Overlays.Placeholder);
    }

    [Fact]
    public async Task Given_Typed_Text_It_Opens_On_The_Items_That_Contain_It_With_None_Active()
    {
        // Arrange
        var cut = RenderCombobox();
        var list = cut.Find(".combobox-content").ReferenceId;

        // Act
        await cut.Find("input").InputAsync(Overlays.City.Default.Name[..3]);

        // Assert
        cut.OptionTexts().Should().Equal(Overlays.City.Default.Name);
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("true");
        cut.Find("input").HasAttribute("aria-activedescendant").Should().BeFalse();

        Overlay.VerifyInvoke("showPopover").Assert.Targets(list);
    }

    [Fact]
    public async Task Given_Typed_Text_In_Another_Case_It_Still_Finds_The_Item()
    {
        // Arrange
        var cut = RenderCombobox();

        // Act
        await cut.Find("input").InputAsync(Overlays.City.Default.Name[..3].ToUpperInvariant());

        // Assert
        cut.OptionTexts().Should().Equal(Overlays.City.Default.Name);
    }

    [Fact]
    public async Task Given_Text_No_Item_Contains_It_Says_There_Are_No_Results()
    {
        // Arrange
        var cut = RenderCombobox();

        // Act
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Assert
        cut.FindAll("[role=option]").Should().BeEmpty();
        cut.Find(".combobox-empty").TextContent.Should().Be("No results.");
    }

    [Fact]
    public async Task Given_A_Filter_It_Decides_Which_Items_Match()
    {
        // Arrange
        var cut = RenderCombobox(parameters => parameters
            .Add(combobox => combobox.Filter, (city, text) => city.State == text));

        var expected = Overlays.Cities
            .Where(city => city.State == Overlays.City.Default.State)
            .Select(city => city.Name);

        // Act
        await cut.Find("input").InputAsync(Overlays.City.Default.State);

        // Assert
        cut.OptionTexts().Should().Equal(expected);
    }

    [Fact]
    public async Task Given_ArrowDown_On_A_Closed_Field_It_Opens_On_The_First_Item()
    {
        // Arrange
        var cut = RenderCombobox();

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        cut.FindAll("[role=option]").Should().HaveCount(Overlays.Cities.Count);
        cut.FindAll("[role=option]")[0].GetAttribute("aria-selected").Should().Be("true");
        cut.ActiveId.Should().Be(cut.FindAll("[role=option]")[0].Id);
        cut.Find("[role=listbox]").GetAttribute("data-navigation").Should().Be("keyboard");
    }

    [Fact]
    public async Task Given_ArrowUp_On_A_Closed_Field_It_Opens_On_The_Last_Item()
    {
        // Arrange
        var cut = RenderCombobox();

        // Act
        await cut.Find("input").KeyDownAsync(Key.Up);

        // Assert
        cut.ActiveId.Should().Be(cut.FindAll("[role=option]")[^1].Id);
    }

    [Fact]
    public async Task Given_ArrowDown_On_The_Last_Item_It_Wraps_To_The_First()
    {
        // Arrange
        var cut = RenderCombobox();
        await cut.Find("input").KeyDownAsync(Key.Up);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        cut.ActiveId.Should().Be(cut.FindAll("[role=option]")[0].Id);
    }

    [Fact]
    public async Task Given_ArrowUp_On_The_First_Item_It_Wraps_To_The_Last()
    {
        // Arrange
        var cut = RenderCombobox();
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Up);

        // Assert
        cut.ActiveId.Should().Be(cut.FindAll("[role=option]")[^1].Id);
    }

    [Fact]
    public async Task Given_ArrowDown_On_An_Open_List_The_Next_Item_Becomes_Active()
    {
        // Arrange
        var cut = RenderCombobox();
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        cut.ActiveId.Should().Be(cut.FindAll("[role=option]")[1].Id);
        cut.FindAll("[aria-selected=true]").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_Alt_ArrowDown_It_Opens_With_No_Item_Active()
    {
        // Arrange
        var cut = RenderCombobox();

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down.HeldWith("Alt"));

        // Assert
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("true");
        cut.Find("input").HasAttribute("aria-activedescendant").Should().BeFalse();
    }

    [Fact]
    public async Task Given_Alt_ArrowUp_On_An_Open_List_It_Closes()
    {
        // Arrange
        var cut = RenderCombobox();
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Up.HeldWith("Alt"));

        // Assert
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Theory]
    [InlineData("Control")]
    [InlineData("Meta")]
    public async Task Given_Control_Or_Meta_With_ArrowDown_The_List_Stays_Closed(string modifier)
    {
        // Arrange
        var cut = RenderCombobox();

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down.HeldWith(modifier));

        // Assert
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Given_Enter_On_An_Active_Item_It_Chooses_It_And_Closes()
    {
        // Arrange
        var chosen = new List<City>();
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.ValueChanged, chosen.Add));
        var list = cut.Find(".combobox-content").ReferenceId;

        await cut.Find("input").InputAsync(Overlays.City.Default.Name[..3]);
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        chosen.Should().Equal(Overlays.City.Default);
        cut.Find("input").GetAttribute("value").Should().Be(Overlays.City.Default.Name);

        cut.Find("input").GetAttribute("aria-expanded").Should().Be("false");
        cut.Find("input").HasAttribute("aria-activedescendant").Should().BeFalse();
        Overlay.VerifyInvoke("hidePopover").Assert.Targets(list);
    }

    [Fact]
    public async Task Given_Enter_With_No_Item_Active_It_Closes_Without_Choosing()
    {
        // Arrange
        var chosen = new List<City>();
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.ValueChanged, chosen.Add));
        await cut.Find("input").InputAsync(Overlays.City.Default.Name[..3]);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        chosen.Should().BeEmpty();
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Given_A_Click_On_An_Option_It_Chooses_That_Item()
    {
        // Arrange
        var chosen = new List<City>();
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.ValueChanged, chosen.Add));
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.Option(Overlays.City.Updated).ClickAsync(new MouseEventArgs());

        // Assert
        chosen.Should().Equal(Overlays.City.Updated);
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Given_The_Pointer_Moves_Over_An_Option_That_Option_Becomes_Active()
    {
        // Arrange
        var cut = RenderCombobox();
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await Pointer.Target.PointerOverAsync(2, "mouse");

        // Assert
        cut.ActiveId.Should().Be(cut.FindAll("[role=option]")[2].Id);
        cut.Find("[role=listbox]").GetAttribute("data-navigation").Should().Be("pointer");
    }

    [Fact]
    public async Task Given_Escape_On_An_Open_List_It_Closes_And_Keeps_The_Typed_Text()
    {
        // Arrange
        var cut = RenderCombobox();
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Escape);

        // Assert
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("false");
        cut.Find("input").GetAttribute("value").Should().Be(Overlays.ForeignCity);
    }

    [Fact]
    public async Task Given_Escape_On_A_Closed_Field_It_Clears_The_Text_And_The_Value()
    {
        // Arrange
        var chosen = new List<City?>();
        var cut = RenderCombobox(parameters => parameters
            .Add(combobox => combobox.Value, Overlays.City.Default)
            .Add(combobox => combobox.ValueChanged, city => chosen.Add(city)));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Escape);

        // Assert
        chosen.Should().ContainSingle();
        chosen[0].Should().BeNull();
        cut.Find("input").GetAttribute("value").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Focus_Leaves_It_Closes_And_Shows_The_Chosen_Item_Again()
    {
        // Arrange
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.Value, Overlays.City.Default));
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Act
        await cut.Find("input").FocusOutAsync(new FocusEventArgs());

        // Assert
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("false");
        cut.Find("input").GetAttribute("value").Should().Be(Overlays.City.Default.Name);
    }

    [Fact]
    public async Task Given_A_Click_On_The_Chevron_It_Opens_On_Every_Item_And_Focuses_The_Field()
    {
        // Arrange
        var cut = RenderCombobox();
        var input = cut.Find("input").ReferenceId;

        // Act
        await cut.Find(".combobox-trigger button").ClickAsync(new MouseEventArgs());

        // Assert
        cut.FindAll("[role=option]").Should().HaveCount(Overlays.Cities.Count);
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("true");

        JSInterop.Assert.LastFocusOn(input);
    }

    [Fact]
    public void Its_Chevron_Is_Named_Left_Out_Of_The_Tab_Order_And_Controls_The_List()
    {
        // Act
        var cut = RenderCombobox();

        // Assert
        cut.Find(".combobox-trigger button").GetAttribute("aria-label").Should().Be("Show options");
        cut.Find(".combobox-trigger button").GetAttribute("tabindex").Should().Be("-1");
        cut.Find(".combobox-trigger button").GetAttribute("aria-controls").Should().Be(cut.Find("[role=listbox]").Id);
        cut.Find(".combobox-trigger button").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Given_A_Chosen_Item_Its_Option_Carries_A_Check()
    {
        // Arrange
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.Value, Overlays.City.Default));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        cut.FindAll("[role=option] [data-icon=check]").Should().ContainSingle();
        cut.Option(Overlays.City.Default).QuerySelector("[data-icon=check]").Should().NotBeNull();
    }

    [Fact]
    public void Given_Open_It_Shows_Every_Item_And_Raises_OnOpened()
    {
        // Arrange
        var opened = 0;

        // Act
        var cut = RenderCombobox(parameters => parameters
            .Add(combobox => combobox.Open, true)
            .Add(combobox => combobox.OnOpened, () => opened++));

        // Assert
        cut.FindAll("[role=option]").Should().HaveCount(Overlays.Cities.Count);
        Overlay.VerifyInvoke("showPopover").Assert.Targets(cut.Find(".combobox-content").ReferenceId);

        opened.Should().Be(1);
    }

    [Fact]
    public async Task Given_The_List_Opens_And_Closes_It_Raises_OpenChanged_Each_Time()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.OpenChanged, changes.Add));
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Escape);

        // Assert
        changes.Should().Equal(true, false);
    }

    [Fact]
    public async Task Given_Typed_Text_It_Raises_InputValueChanged()
    {
        // Arrange
        var texts = new List<string?>();
        var cut = RenderCombobox(parameters => parameters
            .Add(combobox => combobox.InputValueChanged, text => texts.Add(text)));

        // Act
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Assert
        texts.Should().Equal(Overlays.ForeignCity);
    }

    [Fact]
    public void Given_An_InputValue_It_Shows_It_And_Filters_By_It()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters
            .Add(combobox => combobox.Value, Overlays.City.Updated)
            .Add(combobox => combobox.InputValue, Overlays.City.Default.Name[..3])
            .Add(combobox => combobox.Open, true));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be(Overlays.City.Default.Name[..3]);
        cut.OptionTexts().Should().Equal(Overlays.City.Default.Name);
    }

    [Fact]
    public void Given_Disabled_Its_Field_And_Chevron_Are_Disabled()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.Disabled, true));

        // Assert
        cut.Find("input").HasAttribute("disabled").Should().BeTrue();
        cut.Find(".combobox-trigger button").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void Given_Invalid_The_Field_Is_Marked_Invalid()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.Invalid, true));

        // Assert
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Fact]
    public void Given_A_Field_It_Takes_The_Fields_Id_Label_Description_And_State()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters.AddCascadingValue(MarkedField()));

        // Assert
        cut.Find("input").Id.Should().Be(Overlays.FieldId);
        cut.Find("input").GetAttribute("aria-labelledby").Should().Be($"{Overlays.FieldId}-label");
        cut.Find("input").GetAttribute("aria-describedby").Should().Be($"{Overlays.FieldId}-description");
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");
        cut.Find("input").HasAttribute("disabled").Should().BeTrue();
        cut.Find("input").HasAttribute("required").Should().BeTrue();
        cut.Find("input").HasAttribute("aria-label").Should().BeFalse();

        cut.Find("[role=listbox]").GetAttribute("aria-labelledby").Should().Be($"{Overlays.FieldId}-label");
    }

    [Fact]
    public void Given_A_Label_Outside_A_Field_It_Names_The_Field_And_Its_List()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.Label, Overlays.FieldLabel));

        // Assert
        cut.Find("input").GetAttribute("aria-label").Should().Be(Overlays.FieldLabel);
        cut.Find("[role=listbox]").GetAttribute("aria-label").Should().Be(Overlays.FieldLabel);
    }

    [Fact]
    public async Task Given_An_EditContext_A_Choice_Changes_The_Bound_Field()
    {
        // Arrange
        var form = new DeliveryForm();
        var editContext = new EditContext(form);

        var cut = RenderCombobox(parameters => parameters
            .AddCascadingValue(editContext)
            .Add(combobox => combobox.ValueExpression, () => form.City!));

        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        editContext.IsModified(() => form.City!).Should().BeTrue();
    }

    [Fact]
    public void Given_A_Closed_Empty_Field_It_Keeps_The_Arrows_From_Moving_The_Page_Or_The_Caret()
    {
        // Act
        var cut = RenderCombobox();

        // Assert
        Keyboard
            .PreventedKeysOn(cut.Find("input").ReferenceId)
            .Should()
            .Equal("ArrowDown", "ArrowUp", "Alt+ArrowDown", "Alt+ArrowUp");
    }

    [Fact]
    public void Given_Text_In_A_Closed_Field_It_Also_Takes_Escape_Which_Clears_It()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters.Add(combobox => combobox.Value, Overlays.City.Default));

        // Assert
        Keyboard
            .PreventedKeysOn(cut.Find("input").ReferenceId)
            .Should()
            .Equal("ArrowDown", "ArrowUp", "Alt+ArrowDown", "Alt+ArrowUp", "Escape");
    }

    [Fact]
    public async Task Given_An_Open_List_It_Also_Takes_Enter_And_Escape()
    {
        // Arrange
        var cut = RenderCombobox();
        var input = cut.Find("input").ReferenceId;

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        Keyboard
            .PreventedKeysOn(input)
            .Should()
            .Equal("ArrowDown", "ArrowUp", "Alt+ArrowDown", "Alt+ArrowUp", "Enter", "Escape");
    }

    [Fact]
    public async Task Given_It_Leaves_The_Page_It_Releases_Its_Keys()
    {
        // Arrange
        var cut = RenderCombobox();
        var input = cut.Find("input").ReferenceId;

        // Act
        await DisposeComponentsAsync();

        // Assert
        Keyboard.IsReleased(input).Should().BeTrue();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_The_Class_Lands_On_The_Wrapper_And_The_Rest_On_The_Field()
    {
        // Act
        var cut = RenderCombobox(parameters => parameters
            .Add(combobox => combobox.Class, Overlays.CssClass)
            .AddUnmatched("name", Overlays.CssClass));

        // Assert
        cut.Find(".combobox").ClassList.Should().Equal("combobox", Overlays.CssClass);
        cut.Find("input").GetAttribute("name").Should().Be(Overlays.CssClass);
    }

    [Fact]
    public async Task Given_The_Wheel_After_The_Arrows_The_List_Stops_Snapping()
    {
        // Arrange
        var cut = RenderCombobox();
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await Pointer.Target.WheelAsync();

        // Assert
        cut.Find("[role=listbox]").GetAttribute("data-navigation").Should().Be("pointer");
    }

    [Fact]
    public async Task Given_The_Pointer_On_An_Option_The_Matches_No_Longer_Have_The_Active_One_Stays()
    {
        // Arrange
        var cut = RenderCombobox();
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await Pointer.Target.PointerOverAsync(Overlays.Cities.Count, "mouse");

        // Assert
        cut.ActiveId.Should().Be(cut.FindAll("[role=option]")[0].Id);
    }

    [Fact]
    public async Task Given_The_Items_Reorder_Under_The_Active_Option_Enter_Chooses_That_Item()
    {
        // Arrange
        List<City> chosen = [];
        var cut = RenderCombobox(combobox => combobox.Add(cities => cities.ValueChanged, chosen.Add));
        await cut.Find("input").KeyDownAsync(Key.Down);
        cut.Render(combobox => combobox.Add(cities => cities.Items, [.. Overlays.Cities.Reverse()]));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        chosen.Should().Equal(Overlays.Cities[0]);
    }

    [Fact]
    public async Task Given_The_Active_Item_Left_Enter_Chooses_Nothing()
    {
        // Arrange
        List<City> chosen = [];
        var cut = RenderCombobox(combobox => combobox.Add(cities => cities.ValueChanged, chosen.Add));
        await cut.Find("input").KeyDownAsync(Key.Down);
        cut.Render(combobox => combobox.Add(cities => cities.Items, [.. Overlays.Cities.Skip(1)]));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        chosen.Should().BeEmpty();
    }
}
