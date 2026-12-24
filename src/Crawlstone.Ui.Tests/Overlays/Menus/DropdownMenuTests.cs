using Crawlstone.Ui.Overlays;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Overlays.Popovers;
using Crawlstone.Ui.Tests.Overlays.Support;
using Crawlstone.Ui.Tests.Testing.Extensions;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Tests.Overlays.Menus;

public class DropdownMenuTests : OverlaysTestBase
{
    [Fact]
    public void Renders_The_Trigger_Connected_To_A_Closed_Menu_Without_A_Tab_Stop()
    {
        // Act
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));

        // Assert
        cut.Find("button").GetAttribute("popovertarget").Should().Be(cut.Find("[role=menu]").Id);
        cut.Find("button").GetAttribute("aria-haspopup").Should().Be("menu");
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
        cut.Find("button").GetAttribute("aria-controls").Should().Be(cut.Find("[role=menu]").Id);

        cut.Find("[role=menu]").GetAttribute("popover").Should().Be("auto");
        cut.Find("[role=menu]").GetAttribute("aria-labelledby").Should().Be(cut.Find("button").Id);
        cut.Find("[role=menu]").GetAttribute("tabindex").Should().Be("-1");

        cut.FindAll("[role=menuitem]").Select(item => item.GetAttribute("tabindex")).Should().AllBe("-1");
    }

    [Fact]
    public async Task Given_ArrowDown_On_The_Trigger_It_Opens_On_The_First_Item()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters.Add(dropdown => dropdown.OpenChanged, open => changes.Add(open)));

        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        var menu = cut.Find("[role=menu]").ReferenceId;

        // Act
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Assert
        changes.Should().Equal(true);
        Overlay.VerifyInvoke("showPopover").Assert.Targets(menu);

        JSInterop.Assert.LastFocusOn(items[0]);
        cut.FindAll("[role=menuitem]")[0].GetAttribute("tabindex").Should().Be("0");
    }

    [Theory]
    [InlineData("Alt")]
    [InlineData("Control")]
    [InlineData("Meta")]
    public async Task Given_A_Modifier_With_ArrowDown_On_The_Trigger_The_Menu_Stays_Closed(string modifier)
    {
        // Arrange
        var changes = new List<bool>();
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters.Add(dropdown => dropdown.OpenChanged, open => changes.Add(open)));

        // Act
        await cut.Find("button").KeyDownAsync(Key.Down.HeldWith(modifier));

        // Assert
        changes.Should().BeEmpty();
        Overlay.VerifyNotInvoke("showPopover");
    }

    [Fact]
    public async Task Given_ArrowUp_On_The_Trigger_It_Opens_On_The_Last_Item()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        // Act
        await cut.Find("button").KeyDownAsync(Key.Up);

        // Assert
        Overlay.VerifyInvoke("showPopover");

        JSInterop.Assert.LastFocusOn(items[^1]);
        cut.FindAll("[role=menuitem]")[^1].GetAttribute("tabindex").Should().Be("0");
    }

    // The item focus lands on, by its place among the four: the last one wrapped around to, or the second
    [Theory]
    [InlineData("ArrowUp", 3)]
    [InlineData("ArrowDown", 1)]
    public async Task Given_A_Key_On_The_Trigger_While_The_Menu_Opens_It_Moves_On_From_The_First_Item(
        string key, int item)
    {
        // Arrange
        var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var showing = Overlay.SetupVoid("showPopover", _ => true);
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters.Add(dropdown => dropdown.OnOpened, opened.SetResult));

        var items = cut.FindAll("[role=menuitem]").Select(menuItem => menuItem.ReferenceId).ToList();

        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("button").KeyDownAsync(new KeyboardEventArgs { Key = key });
        await cut.InvokeAsync(showing.SetVoidResult);
        await opened.Task;

        // Assert
        JSInterop.Assert.LastFocusOn(items[item]);
        cut.FindAll("[role=menuitem]")[item].GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public async Task Given_A_Letter_While_The_Menu_Opens_Focus_Moves_To_The_Item_It_Starts()
    {
        // Arrange
        var showing = Overlay.SetupVoid("showPopover", _ => true);
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("button").KeyDownAsync(Key.Get(char.ToLowerInvariant(Overlays.MenuActions[2][0])));
        await cut.ReturnShowAsync(showing);

        // Assert
        JSInterop.Assert.LastFocusOn(items[2]);
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public async Task Given_Enter_Or_Space_While_The_Menu_Opens_It_Selects_The_First_Item_And_Closes(string key)
    {
        // Arrange
        var selected = 0;
        var showing = Overlay.SetupVoid("showPopover", _ => true);
        var cut = RenderMenuOnPage(page => SelectableItem(Overlays.MenuActions[0], page, () => selected++));
        var menu = cut.FindComponent<DropdownMenu>();

        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("button").KeyDownAsync(new KeyboardEventArgs { Key = key });
        await menu.ReturnShowAsync(showing);

        // Assert
        selected.Should().Be(1);
        cut.Instance.OpenChanges.Should().Equal(true, false);
    }

    [Fact]
    public async Task Given_An_Arrow_Opening_The_Menu_The_Trigger_Holds_Back_The_Menu_Keys_Until_It_Shows()
    {
        // Arrange
        var showing = Overlay.SetupVoid("showPopover", _ => true);
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var root = cut.Find(".dropdown-menu").ReferenceId;

        // Act
        await cut.Find("button").KeyDownAsync(Key.Down);
        var opening = Keyboard.PreventedKeysOn(root);

        await cut.ReturnShowAsync(showing);
        var shown = Keyboard.PreventedKeysOn(root);

        // Assert
        opening.Should().Equal("ArrowDown", "ArrowUp", "Home", "End", "Enter", " ", "Escape");
        shown.Should().Equal("ArrowDown", "ArrowUp");
    }

    [Fact]
    public async Task Given_Escape_While_The_Menu_Opens_It_Closes_Unannounced_And_Drops_The_Keys_After_It()
    {
        // Arrange
        var opened = 0;
        var changes = new List<bool>();
        var showing = Overlay.SetupVoid("showPopover", _ => true);
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters
                .Add(dropdown => dropdown.OnOpened, () => opened++)
                .Add(dropdown => dropdown.OpenChanged, open => changes.Add(open)));

        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.TypeOnTriggerAsync("Escape");
        await cut.TypeOnTriggerAsync("ArrowDown");
        await cut.ReturnShowAsync(showing);

        // Assert
        opened.Should().Be(0);
        changes.Should().Equal(true, false);
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");

        JSInterop.Assert.LastFocusOn(items[0]);
    }

    [Fact]
    public async Task Given_Tab_While_The_Menu_Opens_It_Closes_Without_Taking_Focus()
    {
        // Arrange
        var opened = 0;
        var changes = new List<bool>();
        var showing = Overlay.SetupVoid("showPopover", _ => true);
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters
                .Add(dropdown => dropdown.OnOpened, () => opened++)
                .Add(dropdown => dropdown.OpenChanged, open => changes.Add(open)));

        var menu = cut.Find("[role=menu]").ReferenceId;

        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.TypeOnTriggerAsync("Tab");
        await cut.ReturnShowAsync(showing);

        // Assert
        opened.Should().Be(0);
        changes.Should().Equal(true, false);
        Overlay.VerifyInvoke("hidePopover").Assert.Targets(menu);

        JSInterop.FocusCalls.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Menu_Closed_And_Opened_Again_Before_It_Showed_The_Keys_Move_From_The_Second_Open()
    {
        // Arrange
        var showing = Overlay.SetupVoid("showPopover", _ => true);
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        GivenThePopoverIs(open: false);

        await cut.Find("button").KeyDownAsync(Key.Down);
        await cut.Find("[role=menu]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Act
        await cut.Find("button").KeyDownAsync(Key.Down);
        await cut.Find("button").KeyDownAsync(Key.Down);
        await cut.ReturnShowAsync(showing);

        // Assert
        JSInterop.Assert.LastFocusOn(items[1]);
        cut.FindAll("[role=menuitem]")[1].GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public async Task Given_An_Open_The_Page_Refused_The_Next_ArrowDown_Opens_The_Menu_On_The_First_Item()
    {
        // Arrange
        var cut = RenderMenuOnRefusingPage(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        await cut.Find("button").KeyDownAsync(Key.Down);
        await cut.Find("button").KeyDownAsync(Key.Down);
        cut.Instance.AllowsOpen = true;

        // Act
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Assert
        Overlay.VerifyInvoke("showPopover", calledTimes: 1);
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("true");

        JSInterop.Assert.LastFocusOn(items[0]);
        JSInterop.FocusCalls.Should().ContainSingle();
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public async Task Given_Enter_Or_Space_On_The_Trigger_The_Opened_Menu_Starts_On_The_First_Item(string key)
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        GivenThePopoverIs(open: true);

        // Act
        await cut.Find("button").KeyDownAsync(new KeyboardEventArgs { Key = key });
        await cut.Find("[role=menu]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        Overlay.VerifyNotInvoke("showPopover");
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("true");

        JSInterop.Assert.LastFocusOn(items[0]);
    }

    [Fact]
    public async Task Given_A_Click_On_The_Trigger_The_Opened_Menu_Takes_Focus_Itself()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var menu = cut.Find("[role=menu]").ReferenceId;

        GivenThePopoverIs(open: true);

        // Act
        await cut.Find("[role=menu]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        JSInterop.Assert.LastFocusOn(menu);
        cut.FindAll("[role=menuitem]").Select(item => item.GetAttribute("tabindex")).Should().AllBe("-1");
    }

    [Fact]
    public async Task Given_ArrowDown_In_The_Menu_Focus_Moves_To_The_Next_Item()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down);

        // Assert
        JSInterop.Assert.LastFocusOn(items[1]);
        cut
            .FindAll("[role=menuitem]")
            .Select(item => item.GetAttribute("tabindex"))
            .Should()
            .Equal("-1", "0", "-1", "-1");
    }

    [Fact]
    public async Task Given_ArrowDown_On_The_Last_Item_Focus_Wraps_To_The_First()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        await cut.Find("button").KeyDownAsync(Key.Up);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down);

        // Assert
        JSInterop.Assert.LastFocusOn(items[0]);
    }

    [Fact]
    public async Task Given_ArrowUp_On_The_First_Item_Focus_Wraps_To_The_Last()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Up);

        // Assert
        JSInterop.Assert.LastFocusOn(items[^1]);
    }

    [Fact]
    public async Task Given_End_Focus_Jumps_To_The_Last_Item()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.End);

        // Assert
        JSInterop.Assert.LastFocusOn(items[^1]);
    }

    [Fact]
    public async Task Given_Home_Focus_Jumps_To_The_First_Item()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        await cut.Find("button").KeyDownAsync(Key.Up);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Home);

        // Assert
        JSInterop.Assert.LastFocusOn(items[0]);
    }

    [Fact]
    public async Task Given_A_Disabled_Item_The_Arrows_Skip_It()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions, disabledIndex: 1));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down);

        // Assert
        JSInterop.Assert.LastFocusOn(items[2]);
    }

    [Fact]
    public async Task Given_A_Disabled_First_Item_The_Menu_Opens_On_The_Next()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions, disabledIndex: 0));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        // Act
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Assert
        JSInterop.Assert.LastFocusOn(items[1]);
    }

    [Fact]
    public async Task Given_A_Letter_Focus_Moves_To_The_Item_It_Starts()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Get(char.ToLowerInvariant(Overlays.MenuActions[2][0])));

        // Assert
        JSInterop.Assert.LastFocusOn(items[2]);
    }

    [Fact]
    public async Task Given_The_Letter_The_Active_Item_Starts_Focus_Moves_On_To_The_Next_Item_It_Starts()
    {
        // Arrange
        string[] texts = [Overlays.SameLetter[0], Overlays.MenuActions[0], Overlays.SameLetter[1]];
        var cut = RenderMenu(MenuItems(texts));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Get(Overlays.SameLetter[1][0]));

        // Assert
        JSInterop.Assert.LastFocusOn(items[2]);
    }

    [Fact]
    public async Task Given_Control_With_The_Letter_An_Item_Starts_Focus_Stays()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var letter = Key.Get(char.ToLowerInvariant(Overlays.MenuActions[2][0]));
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(letter.HeldWith("Control"));

        // Assert
        JSInterop.FocusCalls.Should().ContainSingle();
    }

    [Theory]
    [InlineData("Alt")]
    [InlineData("Control")]
    [InlineData("Meta")]
    public async Task Given_A_Modifier_With_ArrowDown_In_The_Menu_Focus_Stays(string modifier)
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down.HeldWith(modifier));

        // Assert
        JSInterop.FocusCalls.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_An_Item_Shown_Later_Between_Others_The_Arrows_Reach_It_In_Its_Place()
    {
        // Arrange
        var actions = Overlays.MenuActions;
        var without = MenuContent(MenuItems([actions[0]]), MenuItems([actions[2]]));
        var with = MenuContent(MenuItems([actions[0]]), MenuItems([actions[1]]), MenuItems([actions[2]]));
        var cut = RenderMenu(without);
        cut.Render(parameters => parameters.Add(menu => menu.Items, with));
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down);

        // Assert
        cut.FindAll("[role=menuitem]")[1].GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public async Task Given_A_Hundred_Items_The_Arrows_Walk_Them_In_List_Order()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.ManyEntryTexts));
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        var walked = await cut.WalkAsync();

        // Assert
        walked.Should().Equal(Overlays.ManyEntryTexts);
    }

    [Fact]
    public async Task Given_The_Middle_Item_Toggled_Twenty_Times_The_Arrows_Walk_The_List_Each_Time()
    {
        // Arrange
        var actions = Overlays.MenuActions.Take(3).ToList();
        var walks = new List<IReadOnlyList<string>>();
        var without = MenuItems([actions[0], actions[2]]);
        var with = MenuItems(actions);
        var cut = RenderMenu(without);
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        for (var toggle = 0; toggle < 20; toggle++)
        {
            var items = toggle % 2 == 0 ? with : without;
            cut.Render(parameters => parameters.Add(menu => menu.Items, items));
            walks.Add(await cut.WalkAsync());
        }

        // Assert
        walks.Should().BeEquivalentTo(
            Enumerable.Range(0, 20).Select(toggle => toggle % 2 == 0 ? actions : [actions[0], actions[2]]),
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Given_A_Letter_No_Item_Starts_Focus_Stays()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Get(Overlays.SameLetter[0][0]));

        // Assert
        JSInterop.FocusCalls.Should().ContainSingle();
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public async Task Given_Enter_Or_Space_On_An_Item_It_Selects_The_Item_And_Closes(string key)
    {
        // Arrange
        var selected = 0;
        var cut = RenderMenuOnPage(page => SelectableItem(Overlays.MenuActions[0], page, () => selected++));
        var menu = cut.Find("[role=menu]").ReferenceId;

        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(new KeyboardEventArgs { Key = key });

        // Assert
        selected.Should().Be(1);

        cut.Instance.OpenChanges.Should().Equal(true, false);
        Overlay.VerifyInvoke("hidePopover").Assert.Targets(menu);
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Given_A_Click_On_An_Item_It_Selects_The_Item_And_Closes()
    {
        // Arrange
        var selected = 0;
        var cut = RenderMenuOnPage(page => SelectableItem(Overlays.MenuActions[0], page, () => selected++));

        GivenThePopoverIs(open: true);
        await cut.Find("[role=menu]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Act
        await cut.Find("[role=menuitem]").ClickAsync(new MouseEventArgs());

        // Assert
        selected.Should().Be(1);

        Overlay.VerifyInvoke("hidePopover");
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Theory]
    [InlineData("Escape")]
    [InlineData("Tab")]
    public async Task Given_Escape_Or_Tab_It_Hides_The_Menu_Which_Returns_Focus_To_The_Trigger(string key)
    {
        // Arrange
        var changes = new List<bool>();
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters.Add(dropdown => dropdown.OpenChanged, open => changes.Add(open)));

        var menu = cut.Find("[role=menu]").ReferenceId;

        await cut.Find("button").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(new KeyboardEventArgs { Key = key });

        // Assert
        changes.Should().Equal(true, false);
        Overlay.VerifyInvoke("hidePopover").Assert.Targets(menu);
        cut.FindAll("[role=menuitem]").Select(item => item.GetAttribute("tabindex")).Should().AllBe("-1");
    }

    [Fact]
    public async Task Given_A_Click_Outside_It_Raises_OpenChanged_And_Drops_The_Tab_Stop()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters.Add(dropdown => dropdown.OpenChanged, open => changes.Add(open)));

        await cut.Find("button").KeyDownAsync(Key.Down);
        GivenThePopoverIs(open: false);

        // Act
        await cut.Find("[role=menu]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        changes.Should().Equal(true, false);
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("[role=menuitem]").Select(item => item.GetAttribute("tabindex")).Should().AllBe("-1");
    }

    [Fact]
    public async Task Given_A_Mouse_Over_An_Item_Focus_Moves_To_It()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var items = cut.FindAll("[role=menuitem]").Select(item => item.ReferenceId).ToList();

        // Act
        await Pointer.Target.PointerOverAsync(2, "mouse");

        // Assert
        JSInterop.Assert.LastFocusOn(items[2]);
        cut.FindAll("[role=menuitem]")[2].GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public async Task Given_A_Touch_Over_An_Item_Focus_Stays()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));

        // Act
        await Pointer.Target.PointerOverAsync(2, "touch");

        // Assert
        JSInterop.FocusCalls.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Mouse_Over_A_Disabled_Item_Focus_Stays()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions, disabledIndex: 2));

        // Act
        await Pointer.Target.PointerOverAsync(2, "mouse");

        // Assert
        JSInterop.FocusCalls.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_The_Mouse_Leaves_The_Item_The_Menu_Takes_Focus_Back()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var menu = cut.Find("[role=menu]").ReferenceId;
        await Pointer.Target.PointerOverAsync(2, "mouse");

        // Act
        await Pointer.Target.PointerLeftAsync(2);

        // Assert
        JSInterop.Assert.LastFocusOn(menu);
        cut.FindAll("[role=menuitem]").Select(item => item.GetAttribute("tabindex")).Should().AllBe("-1");
    }

    [Fact]
    public void It_Keeps_The_Keys_Its_Trigger_Opens_It_With_From_Scrolling_The_Page()
    {
        // Act
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));

        // Assert
        Keyboard.PreventedKeysOn(cut.Find(".dropdown-menu").ReferenceId).Should().Equal("ArrowDown", "ArrowUp");
    }

    [Fact]
    public void It_Keeps_The_Keys_It_Moves_And_Acts_With_From_Scrolling_The_Page_But_Not_Tab()
    {
        // Act
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));

        // Assert
        Keyboard
            .PreventedKeysOn(cut.Find("[role=menu]").ReferenceId)
            .Should()
            .Equal("ArrowDown", "ArrowUp", "Home", "End", "Enter", " ", "Escape");
    }

    [Fact]
    public async Task Given_It_Leaves_The_Page_It_Releases_Its_Keys()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var root = cut.Find(".dropdown-menu").ReferenceId;
        var menu = cut.Find("[role=menu]").ReferenceId;

        // Act
        await DisposeComponentsAsync();

        // Assert
        Keyboard.IsReleased(root).Should().BeTrue();
        Keyboard.IsReleased(menu).Should().BeTrue();
    }

    [Fact]
    public void Given_An_Align_It_Lines_The_Menu_Up_With_That_Edge_Of_The_Trigger()
    {
        // Act
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters.Add(dropdown => dropdown.Align, PopoverAlign.End));

        // Assert
        cut.Find("[role=menu]").GetAttribute("data-align").Should().Be("end");
        cut.Find("[role=menu]").GetAttribute("style").Should().Contain("position-area: block-end span-inline-start;");
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Root()
    {
        // Act
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            parameters => parameters
                .Add(dropdown => dropdown.Class, Overlays.CssClass)
                .AddUnmatched("data-testid", Overlays.CssClass));

        // Assert
        cut.Find(".dropdown-menu").ClassList.Should().Equal("dropdown-menu", Overlays.CssClass);
        cut.Find(".dropdown-menu").GetAttribute("data-testid").Should().Be(Overlays.CssClass);
    }

    [Fact]
    public void Given_An_Entry_Of_A_Type_It_Does_Not_Know_The_Render_Fails_Naming_The_Type()
    {
        // Act
        var render = () => RenderMenu([new ForeignMenuEntry()]);

        // Assert
        render.Should().Throw<UnknownEntryException>().WithMessage($"*{nameof(ForeignMenuEntry)}*");
    }

    [Fact]
    public async Task Given_The_Items_Reorder_Under_The_Focus_Enter_Selects_The_Item_It_Was_On()
    {
        // Arrange
        List<string> ran = [];
        var cut = RenderMenu(RecordingItems(Overlays.MenuActions, ran));
        var focused = cut.FindAll("[role=menuitem]")[0].ReferenceId;
        var reversed = RecordingItems([.. Overlays.MenuActions.Reverse()], ran);
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down);
        cut.Render(menu => menu.Add(dropdown => dropdown.Items, reversed));

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Enter);

        // Assert
        JSInterop.Assert.LastFocusOn(focused);
        ran.Should().Equal(Overlays.MenuActions[0]);
    }

    [Fact]
    public async Task Given_The_Item_With_Focus_Left_The_Menu_Takes_Focus_And_Enter_Selects_Nothing()
    {
        // Arrange
        List<string> ran = [];
        var cut = RenderMenu(RecordingItems(Overlays.MenuActions, ran));
        var menu = cut.Find("[role=menu]").ReferenceId;
        var shorter = RecordingItems([.. Overlays.MenuActions.Skip(1)], ran);
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down);
        cut.Render(parameters => parameters.Add(dropdown => dropdown.Items, shorter));

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Enter);

        // Assert
        JSInterop.Assert.LastFocusOn(menu);
        ran.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_The_Items_Change_While_The_Menu_Closes_The_Clicked_Item_Runs()
    {
        // Arrange
        List<string> ran = [];
        var hiding = Overlay.SetupVoid("hidePopover", _ => true);
        var cut = RenderMenu(RecordingItems(Overlays.MenuActions, ran));
        var click = cut.FindAll("[role=menuitem]")[1].ClickAsync();
        var reversed = RecordingItems([.. Overlays.MenuActions.Reverse()], ran);
        cut.Render(menu => menu.Add(dropdown => dropdown.Items, reversed));

        // Act
        await cut.InvokeAsync(hiding.SetVoidResult);
        await click;

        // Assert
        ran.Should().Equal(Overlays.MenuActions[1]);
    }

    [Fact]
    public async Task Given_The_First_Item_Left_Above_A_Separator_The_Focus_Follows_Its_Item()
    {
        // Arrange
        var content = MenuContent(
            MenuItems([Overlays.MenuActions[0]]),
            [new DropdownMenuSeparator()],
            MenuItems([Overlays.MenuActions[1]]));

        var cut = RenderMenu(content);
        var focused = cut.FindAll("[role=menuitem]")[1].ReferenceId;
        await cut.Find("[role=menu]").KeyDownAsync(Key.End);

        // Act
        cut.Render(menu => menu.Add(dropdown => dropdown.Items, [.. content.Skip(1)]));

        // Assert
        JSInterop.Assert.LastFocusOn(focused);
        cut.Find("[role=menuitem]").GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public async Task Given_One_Of_Two_Items_Of_The_Same_Text_Left_Enter_Selects_Nothing()
    {
        // Arrange
        List<string> ran = [];
        var twice = RecordingItems([Overlays.MenuActions[0], Overlays.MenuActions[0]], ran);
        var cut = RenderMenu(twice);
        await cut.Find("[role=menu]").KeyDownAsync(Key.Down);
        cut.Render(menu => menu.Add(dropdown => dropdown.Items, [.. twice.Skip(1)]));

        // Act
        await cut.Find("[role=menu]").KeyDownAsync(Key.Enter);

        // Assert
        ran.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_An_Item_Selected_Before_The_Menu_Closed_Neither_It_Nor_Its_Neighbour_Runs_After_It()
    {
        // Arrange
        List<string> ran = [];
        var hiding = Overlay.SetupVoid("hidePopover", _ => true);
        var cut = RenderMenu(RecordingItems(Overlays.MenuActions, ran));
        var first = cut.FindAll("[role=menuitem]")[0].ClickAsync();

        // Act
        var again = cut.FindAll("[role=menuitem]")[0].ClickAsync();
        var neighbour = cut.FindAll("[role=menuitem]")[1].ClickAsync();
        await cut.InvokeAsync(hiding.SetVoidResult);
        await Task.WhenAll(first, again, neighbour);

        // Assert
        ran.Should().Equal(Overlays.MenuActions[0]);
    }

    [Fact]
    public async Task Given_An_Item_Whose_Action_Runs_It_Only_Closes_The_Menu_Opened_Again()
    {
        // Arrange
        var runs = 0;
        var work = new TaskCompletionSource();
        var cut = RenderMenuWithItem(HeldItem(Overlays.MenuActions[0], work.Task, () => runs++));
        var first = cut.Find("[role=menuitem]").ClickAsync();

        // Act
        var second = cut.Find("[role=menuitem]").ClickAsync();

        // Assert
        runs.Should().Be(1);
        Overlay.VerifyInvoke("hidePopover", calledTimes: 2);
        await cut.InvokeAsync(work.SetResult);
        await Task.WhenAll(first, second);
    }

    [Fact]
    public void Given_A_Menu_The_Browser_Moves_Focus_Into_It_As_It_Opens()
    {
        // Act
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));

        // Assert
        cut.Find("[role=menu]").HasAttribute("autofocus").Should().BeTrue();
        Overlay.VerifyInvoke("openOnArrows");
    }

    [Theory]
    [InlineData("Enter", "ArrowDown", false)]
    [InlineData("Enter", "End", true)]
    [InlineData(" ", "ArrowUp", true)]
    public async Task Given_A_Key_In_The_Menu_Before_The_News_That_It_Opened_It_Moves_On_From_Where_It_Opens(
        string opening, string key, bool isLast)
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        var expected = isLast ? Overlays.MenuActions.Count - 1 : 1;
        var item = cut.FindAll("[role=menuitem]")[expected].ReferenceId;
        GivenThePopoverIs(open: true);
        await cut.TypeOnTriggerAsync(opening);
        await cut.Find("[role=menu]").KeyDownAsync(new KeyboardEventArgs { Key = key });

        // Act
        await cut.Find("[role=menu]").TriggerEventAsync("ontoggle", EventArgs.Empty);

        // Assert
        cut.ActiveItemText().Should().Be(Overlays.MenuActions[expected]);
        JSInterop.Assert.LastFocusOn(item);
    }

    [Fact]
    public async Task Given_A_Click_On_An_Item_Before_The_News_That_The_Menu_Opened_It_Stays_Closed()
    {
        // Arrange
        List<bool> changes = [];
        var asking = Overlay.Setup<bool>("isPopoverOpen", _ => true);
        var cut = RenderMenu(
            MenuItems(Overlays.MenuActions),
            menu => menu.Add(dropdown => dropdown.OpenChanged, (bool open) => changes.Add(open)));

        var toggle = cut.Find("[role=menu]").TriggerEventAsync("ontoggle", EventArgs.Empty);
        await cut.Find("[role=menuitem]").ClickAsync();

        // Act
        await cut.InvokeAsync(() => asking.SetResult(true));
        await toggle;

        // Assert
        changes.Should().BeEmpty();
        cut.Find("button").GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public async Task Given_The_Focused_Item_Is_Gone_From_The_Page_A_Key_Fails_Nothing()
    {
        // Arrange
        var cut = RenderMenu(MenuItems(Overlays.MenuActions));
        GivenFocusFails();

        // Act
        var press = () => cut.Find("[role=menu]").KeyDownAsync(Key.End);

        // Assert
        await press.Should().NotThrowAsync();
    }
}
