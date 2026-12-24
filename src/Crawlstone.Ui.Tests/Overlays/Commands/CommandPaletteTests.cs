using Crawlstone.Ui.Overlays;
using Crawlstone.Ui.Overlays.Commands;
using Crawlstone.Ui.Overlays.Dialogs;
using Crawlstone.Ui.Tests.Overlays.Support;

namespace Crawlstone.Ui.Tests.Overlays.Commands;

public class CommandPaletteTests : OverlaysTestBase
{
    [Fact]
    public void Given_Closed_It_Renders_An_Empty_Dialog_It_Does_Not_Open()
    {
        // Act
        var cut = Render<CommandPalette>(parameters => parameters
            .Add(palette => palette.Title, Overlays.PaletteTitle)
            .Add(palette => palette.Items, CommandItems(Overlays.PaletteCommands)));

        // Assert
        cut.Find("dialog").GetAttribute("data-state").Should().Be("closed");
        cut.Find("dialog").ChildElementCount.Should().Be(0);

        Overlay.VerifyNotInvoke("showModal");
    }

    [Fact]
    public void Given_Open_It_Opens_Modally_With_Light_Dismiss()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Assert
        cut.Find("dialog").GetAttribute("data-state").Should().Be("open");
        cut.Find("dialog").GetAttribute("closedby").Should().Be("any");

        Overlay.VerifyInvoke("showModal");
    }

    [Fact]
    public void Given_Open_Its_Title_Names_The_Dialog_The_Field_And_The_List_For_Screen_Readers_Only()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Assert
        cut.Find("h2").TextContent.Should().Be(Overlays.PaletteTitle);
        cut.Find("h2").ClassList.Should().Contain("sr-only");

        cut.Find("dialog").GetAttribute("aria-labelledby").Should().Be(cut.Find("h2").Id);
        cut.Find("input").GetAttribute("aria-labelledby").Should().Be(cut.Find("h2").Id);
        cut.Find("[role=listbox]").GetAttribute("aria-labelledby").Should().Be(cut.Find("h2").Id);
    }

    [Fact]
    public void Given_Open_Its_Field_Takes_Focus_And_Controls_The_List()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Assert
        cut.Find("input").GetAttribute("role").Should().Be("combobox");
        cut.Find("input").HasAttribute("autofocus").Should().BeTrue();
        cut.Find("input").GetAttribute("aria-autocomplete").Should().Be("list");
        cut.Find("input").GetAttribute("aria-expanded").Should().Be("true");
        cut.Find("input").GetAttribute("aria-controls").Should().Be(cut.Find("[role=listbox]").Id);
        cut.Find("input").GetAttribute("placeholder").Should().Be("Search or run");
    }

    [Fact]
    public void Given_A_Placeholder_It_Shows_It_In_The_Empty_Field()
    {
        // Act
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters.Add(palette => palette.Placeholder, Overlays.Placeholder));

        // Assert
        cut.Find("input").GetAttribute("placeholder").Should().Be(Overlays.Placeholder);
    }

    [Fact]
    public void Given_A_Description_It_Describes_The_Dialog_For_Screen_Readers_Only()
    {
        // Act
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters.Add(palette => palette.Description, Overlays.Dialog.Description));

        // Assert
        cut.Find("p.sr-only").TextContent.Should().Be(Overlays.Dialog.Description);
        cut.Find("dialog").GetAttribute("aria-describedby").Should().Be(cut.Find("p.sr-only").Id);
    }

    [Fact]
    public void Given_Open_The_First_Command_Is_Active()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Assert
        cut.ActiveId.Should().Be(cut.FindAll("[role=option]")[0].Id);
        cut
            .FindAll("[role=option]")
            .Select(option => option.GetAttribute("aria-selected"))
            .Should()
            .Equal("true", "false", "false", "false");
    }

    [Fact]
    public async Task Given_ArrowDown_The_Next_Command_Becomes_Active()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(1));
        cut.Find("[role=listbox]").GetAttribute("data-navigation").Should().Be("keyboard");
    }

    [Fact]
    public async Task Given_ArrowUp_On_The_First_Command_It_Wraps_To_The_Last()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Up);

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(Overlays.PaletteCommands.Count - 1));
    }

    [Fact]
    public async Task Given_ArrowDown_On_The_Last_Command_It_Wraps_To_The_First()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));
        await cut.Find("input").KeyDownAsync(Key.Up);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(0));
    }

    [Theory]
    [InlineData("Alt")]
    [InlineData("Control")]
    [InlineData("Meta")]
    public async Task Given_A_Modifier_With_ArrowDown_The_First_Command_Stays_Active(string modifier)
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down.HeldWith(modifier));

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(0));
    }

    [Fact]
    public async Task Given_A_Disabled_Command_The_Arrows_Pass_Over_It()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands, disabledIndex: 1));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(2));
    }

    [Fact]
    public async Task Given_A_Command_Shown_Later_Between_Others_The_Arrows_Reach_It_In_Its_Place()
    {
        // Arrange
        var commands = Overlays.PaletteCommands;
        var without = PaletteContent(CommandItems([commands[0]]), CommandItems([commands[2]]));
        var with = CommandItems([commands[0], commands[1], commands[2]]);
        var cut = RenderPalette(without);
        cut.Render(parameters => parameters.Add(palette => palette.Items, with));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Assert
        cut.ActiveId.Should().Be(cut.OptionId(1));
    }

    [Fact]
    public async Task Given_A_Hundred_Commands_The_Arrows_Walk_Them_In_List_Order()
    {
        // Arrange
        var cut = RenderPalette(CommandItemsOf(Overlays.ManyEntryTexts));

        // Act
        var walked = await cut.WalkAsync();

        // Assert
        walked.Should().Equal(Overlays.ManyEntryTexts);
    }

    [Fact]
    public async Task Given_The_Middle_Command_Toggled_Twenty_Times_The_Arrows_Walk_The_List_Each_Time()
    {
        // Arrange
        var texts = Overlays.PaletteCommands.Select(command => command.Text).Take(3).ToList();
        var walks = new List<IReadOnlyList<string>>();
        var without = CommandItemsOf([texts[0], texts[2]]);
        var with = CommandItemsOf(texts);
        var cut = RenderPalette(without);

        // Act
        for (var toggle = 0; toggle < 20; toggle++)
        {
            var items = toggle % 2 == 0 ? with : without;
            cut.Render(parameters => parameters.Add(palette => palette.Items, items));
            walks.Add(await cut.WalkAsync());
        }

        // Assert
        walks.Should().BeEquivalentTo(
            Enumerable.Range(0, 20).Select(toggle => toggle % 2 == 0 ? texts : [texts[0], texts[2]]),
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Given_The_Page_Renders_Again_With_New_Callbacks_The_Command_Moved_To_Stays_Active()
    {
        // Arrange
        var runs = new List<string>();
        var texts = Overlays.PaletteCommands.Select(command => command.Text).ToList();

        var cut = RenderPaletteOnPage(page =>
        [
            .. texts.Select(text => new CommandItem(text, OnSelect: page.Selecting(() => runs.Add(text))))
        ]);

        var palette = cut.FindComponent<CommandPalette>();
        await palette.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.InvokeAsync(cut.Instance.Refresh);

        // Assert
        palette.ActiveText().Should().Be(texts[1]);
    }

    [Fact]
    public async Task Given_Two_Commands_Of_One_Text_The_Second_Moved_To_Stays_Active_When_The_Page_Renders_Again()
    {
        // Arrange
        var headings = Overlays.Headings;
        var shared = Overlays.ManyEntryTexts[0];
        var other = Overlays.ManyEntryTexts[1];

        var cut = RenderPaletteOnPage(_ =>
        [
            new CommandGroup(headings[0], [new CommandItem(shared)]),
            new CommandGroup(headings[1], [new CommandItem(other)]),
            new CommandGroup(headings[2], [new CommandItem(shared)])
        ]);

        var palette = cut.FindComponent<CommandPalette>();
        await palette.Find("input").KeyDownAsync(Key.Down);
        await palette.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.InvokeAsync(cut.Instance.Refresh);

        // Assert
        palette.ActiveId.Should().Be(palette.OptionId(2));
    }

    [Fact]
    public async Task Given_Loose_Commands_Around_A_Group_The_Arrows_Walk_Them_In_List_Order_From_The_First()
    {
        // Arrange
        var commands = Overlays.PaletteCommands;

        var cut = RenderPalette(PaletteContent(
            CommandItems([commands[0]]),
            CommandGroupOf(Overlays.GroupHeading, [commands[1]]),
            CommandItems([commands[2]])));

        // Act
        var walked = await cut.WalkAsync();

        // Assert
        walked.Should().Equal(commands[0].Text, commands[1].Text, commands[2].Text);
    }

    [Fact]
    public async Task Given_A_Group_Before_A_Loose_Command_The_Arrows_Walk_Them_In_List_Order_From_The_First()
    {
        // Arrange
        var commands = Overlays.PaletteCommands;

        var cut = RenderPalette(PaletteContent(
            CommandGroupOf(Overlays.GroupHeading, [commands[0], commands[1]]),
            CommandItems([commands[2]])));

        // Act
        var walked = await cut.WalkAsync();

        // Assert
        walked.Should().Equal(commands[0].Text, commands[1].Text, commands[2].Text);
    }

    [Fact]
    public async Task Given_Typed_Text_It_Shows_Only_The_Commands_That_Contain_It_The_First_Active()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));
        await cut.Find("input").KeyDownAsync(Key.Down);

        // Act
        await cut.Find("input").InputAsync(Overlays.PaletteCommands[2].Word.ToUpperInvariant());

        // Assert
        cut.CommandTexts().Should().Equal(Overlays.PaletteCommands[2].Text);
        cut.ActiveId.Should().Be(cut.OptionId(0));
    }

    [Fact]
    public async Task Given_Text_No_Command_Contains_It_Says_There_Are_No_Results()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Act
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Assert
        cut.FindAll("[role=option]").Should().BeEmpty();
        cut.Find(".command-palette-empty").TextContent.Should().Be("No results.");
        cut.Find("input").HasAttribute("aria-activedescendant").Should().BeFalse();
    }

    [Fact]
    public void Given_No_Commands_And_Nothing_Typed_It_Says_Nothing_About_Results()
    {
        // Act
        var cut = RenderPalette([]);

        // Assert
        cut.FindAll(".command-palette-empty").Should().BeEmpty();
    }

    [Fact]
    public void Given_Commands_That_Match_It_Shows_No_Empty_State()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Assert
        cut.FindAll(".command-palette-empty").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Enter_It_Closes_The_Palette_Then_Runs_The_Active_Command()
    {
        // Arrange
        var runs = new List<string>();
        var text = Overlays.PaletteCommands[0].Text;
        var cut = RenderPaletteOnPage(page => RunnableCommand(text, page, () => runs.Add(text)));

        var dialog = Overlay.VerifyInvoke("showModal").TargetId;

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        runs.Should().Equal(text);

        cut.Instance.OpenChanges.Should().Equal(false);
        Overlay.VerifyInvoke("close").Assert.Targets(dialog);
        cut.Find("dialog").ChildElementCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_Enter_With_No_Command_Left_It_Runs_Nothing_And_Stays_Open()
    {
        // Arrange
        var runs = 0;
        var cut = RenderPaletteOnPage(page => RunnableCommand(Overlays.PaletteCommands[0].Text, page, () => runs++));
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        runs.Should().Be(0);
        Overlay.VerifyNotInvoke("close");
    }

    [Fact]
    public async Task Given_Escape_Or_A_Click_Outside_It_Raises_OpenChanged_And_Drops_The_Content()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters.Add(palette => palette.OpenChanged, open => changes.Add(open)));

        // Act
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        changes.Should().Equal(false);
        cut.Find("dialog").ChildElementCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_It_Closed_The_Next_Opening_Starts_With_An_Empty_Field_And_Every_Command()
    {
        // Arrange
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));
        await cut.Find("input").InputAsync(Overlays.PaletteCommands[0].Word);
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        // Act
        cut.Render(parameters => parameters.Add(palette => palette.Open, true));

        // Assert
        cut.Find("input").GetAttribute("value").Should().BeEmpty();
        cut.FindAll("[role=option]").Should().HaveCount(Overlays.PaletteCommands.Count);
    }

    [Fact]
    public async Task Given_Typed_Text_QueryChanged_Is_Raised_With_It()
    {
        // Arrange
        var queries = new List<string>();
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters.Add(palette => palette.QueryChanged, queries.Add));

        // Act
        await cut.Find("input").InputAsync(Overlays.PaletteCommands[1].Word);

        // Assert
        queries.Should().Equal(Overlays.PaletteCommands[1].Word);
    }

    [Fact]
    public void Given_A_Query_The_Field_Shows_It_And_Only_The_Commands_That_Contain_It()
    {
        // Act
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters.Add(palette => palette.Query, Overlays.PaletteCommands[1].Word));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be(Overlays.PaletteCommands[1].Word);
        cut.CommandTexts().Should().Equal(Overlays.PaletteCommands[1].Text);
    }

    [Fact]
    public async Task Given_A_Filter_That_Keeps_Every_Command_Text_No_Command_Contains_Leaves_Them_All()
    {
        // Arrange
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters.Add(palette => palette.Filter, (_, _) => true));

        // Act
        await cut.Find("input").InputAsync(Overlays.ForeignCity);

        // Assert
        cut.CommandTexts().Should().Equal(Overlays.PaletteCommands.Select(command => command.Text));
        cut.FindAll(".command-palette-empty").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Page_That_Searches_As_One_Types_The_Commands_It_Finds_Later_Show_The_First_Active()
    {
        // Arrange
        var queries = new List<string>();
        var found = new TaskCompletionSource<IReadOnlyList<CommandEntry>>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var cut = Render<CommandSearchPage>(page => page
            .Add(search => search.Title, Overlays.PaletteTitle)
            .Add(search => search.Search, query =>
            {
                queries.Add(query);
                return found.Task;
            }));

        var palette = cut.FindComponent<CommandPalette>();
        var typing = palette.Find("input").InputAsync(Overlays.ForeignCity);

        // Act
        found.SetResult(CommandItems(Overlays.PaletteCommands));
        await typing;
        await palette.WaitForStateAsync(() => palette.CommandTexts().Count > 0, Timeouts.Render);

        // Assert
        queries.Should().Equal(Overlays.ForeignCity);

        palette.Find("input").GetAttribute("value").Should().Be(Overlays.ForeignCity);
        palette.CommandTexts().Should().Equal(Overlays.PaletteCommands.Select(command => command.Text));
        palette.ActiveId.Should().Be(palette.OptionId(0));
    }

    [Fact]
    public async Task Given_It_Closes_QueryChanged_Is_Raised_With_An_Empty_Query()
    {
        // Arrange
        var queries = new List<string>();
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters.Add(palette => palette.QueryChanged, queries.Add));

        await cut.Find("input").InputAsync(Overlays.PaletteCommands[0].Word);

        // Act
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        queries.Should().Equal(Overlays.PaletteCommands[0].Word, "");
    }

    [Fact]
    public void Given_Open_It_Shows_Escape_As_The_Key_That_Closes_It()
    {
        // Act
        var cut = RenderPalette(CommandItems(Overlays.PaletteCommands));

        // Assert
        cut.Find(".command-palette-search kbd").TextContent.Should().Be("Esc");
    }

    [Fact]
    public void Given_A_Footer_It_Shows_It_Under_The_List()
    {
        // Act
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters.Add(palette => palette.Footer, Text(Overlays.Hint)));

        // Assert
        cut.Find("[role=listbox] ~ .command-palette-footer").TextContent.Should().Be(Overlays.Hint);
    }

    [Fact]
    public void It_Keeps_The_Arrows_And_Enter_From_Moving_The_Page_Or_The_Caret()
    {
        // Act
        RenderPalette(CommandItems(Overlays.PaletteCommands));
        var input = Keyboard.VerifyInvoke("preventKeys").TargetId;

        // Assert
        Keyboard.PreventedKeysOn(input).Should().Equal("ArrowDown", "ArrowUp", "Enter");
    }

    [Fact]
    public async Task Given_It_Leaves_The_Page_It_Releases_Its_Keys()
    {
        // Arrange
        RenderPalette(CommandItems(Overlays.PaletteCommands));
        var input = Keyboard.VerifyInvoke("preventKeys").TargetId;

        // Act
        await DisposeComponentsAsync();

        // Assert
        Keyboard.IsReleased(input).Should().BeTrue();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Dialog()
    {
        // Act
        var cut = RenderPalette(
            CommandItems(Overlays.PaletteCommands),
            parameters => parameters
                .Add(palette => palette.Class, Overlays.CssClass)
                .AddUnmatched("data-testid", Overlays.CssClass));

        // Assert
        cut.Find("dialog").ClassList.Should().Equal("command-palette", Overlays.CssClass);
        cut.Find("dialog").GetAttribute("data-testid").Should().Be(Overlays.CssClass);
    }

    [Fact]
    public void Given_An_Entry_Of_A_Type_It_Does_Not_Know_The_Render_Fails_Naming_The_Type()
    {
        // Act
        var render = () => RenderPalette([new ForeignCommandEntry()]);

        // Assert
        render.Should().Throw<UnknownEntryException>().WithMessage($"*{nameof(ForeignCommandEntry)}*");
    }

    [Fact]
    public async Task Given_The_Commands_Change_While_It_Closes_The_Clicked_Command_Runs()
    {
        // Arrange
        List<string> ran = [];
        var closing = Overlay.SetupVoid("close", _ => true);
        var cut = RenderPalette(RecordingCommands(Overlays.PaletteCommands, ran));
        var click = cut.FindAll("[role=option]")[1].ClickAsync();
        cut.Render(palette => palette.Add(
            commands => commands.Items, RecordingCommands([.. Overlays.PaletteCommands.Skip(2)], ran)));

        // Act
        await cut.InvokeAsync(closing.SetVoidResult);
        await click;

        // Assert
        ran.Should().Equal(Overlays.PaletteCommands[1].Text);
    }

    [Fact]
    public async Task Given_The_Commands_Reorder_While_It_Closes_Enter_Runs_The_Command_It_Was_On()
    {
        // Arrange
        List<string> ran = [];
        var closing = Overlay.SetupVoid("close", _ => true);
        var cut = RenderPalette(RecordingCommands(Overlays.PaletteCommands, ran));
        await cut.Find("input").KeyDownAsync(Key.Down);
        var enter = cut.Find("input").KeyDownAsync(Key.Enter);
        cut.Render(palette => palette.Add(
            commands => commands.Items, RecordingCommands([.. Overlays.PaletteCommands.Reverse()], ran)));

        // Act
        await cut.InvokeAsync(closing.SetVoidResult);
        await enter;

        // Assert
        ran.Should().Equal(Overlays.PaletteCommands[1].Text);
    }

    [Fact]
    public async Task Given_The_Commands_Shrink_Before_The_One_Moved_To_Enter_Runs_It()
    {
        // Arrange
        List<string> ran = [];
        var cut = RenderPalette(RecordingCommands(Overlays.PaletteCommands, ran));
        await cut.Find("input").KeyDownAsync(Key.Down);
        await cut.Find("input").KeyDownAsync(Key.Down);
        cut.Render(palette => palette.Add(
            commands => commands.Items, RecordingCommands([.. Overlays.PaletteCommands.Skip(1)], ran)));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        ran.Should().Equal(Overlays.PaletteCommands[2].Text);
    }

    [Fact]
    public async Task Given_One_Of_Two_Commands_Of_The_Same_Text_Left_Enter_Runs_Nothing()
    {
        // Arrange
        List<string> ran = [];
        var command = Overlays.PaletteCommands[0];
        var cut = RenderPalette(RecordingCommands([command, command, Overlays.PaletteCommands[1]], ran));
        await cut.Find("input").KeyDownAsync(Key.Down);
        cut.Render(palette => palette.Add(
            commands => commands.Items, RecordingCommands([command, Overlays.PaletteCommands[1]], ran)));

        // Act
        await cut.Find("input").KeyDownAsync(Key.Enter);

        // Assert
        ran.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Command_Chosen_Before_The_Palette_Closed_Neither_It_Nor_Its_Neighbour_Runs_After_It()
    {
        // Arrange
        List<string> ran = [];
        var closing = Overlay.SetupVoid("close", _ => true);
        var cut = RenderPalette(RecordingCommands(Overlays.PaletteCommands, ran));
        var first = cut.FindAll("[role=option]")[0].ClickAsync();

        // Act
        var again = cut.Find("input").KeyDownAsync(Key.Enter);
        var neighbour = cut.FindAll("[role=option]")[1].ClickAsync();
        await cut.InvokeAsync(closing.SetVoidResult);
        await Task.WhenAll(first, again, neighbour);

        // Assert
        ran.Should().Equal(Overlays.PaletteCommands[0].Text);
    }

    [Fact]
    public async Task Given_A_Command_Whose_Action_Runs_It_Starts_No_Second_Time_In_A_Palette_Opened_Again()
    {
        // Arrange
        var runs = 0;
        var work = new TaskCompletionSource();
        var command = HeldCommand(Overlays.PaletteCommands[0].Text, work.Task, () => runs++);
        var cut = RenderPalette([command]);
        var first = cut.Find("[role=option]").ClickAsync();
        cut.Render(palette => palette.Add(commands => commands.Open, true));

        // Act
        var second = cut.Find("[role=option]").ClickAsync();

        // Assert
        runs.Should().Be(1);
        await cut.InvokeAsync(work.SetResult);
        await Task.WhenAll(first, second);
    }
}
