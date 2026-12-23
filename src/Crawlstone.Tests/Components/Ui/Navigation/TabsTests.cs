using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Components.Ui.Navigation;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Navigation.Support;
using Crawlstone.Tests.Testing.Components;

namespace Crawlstone.Tests.Components.Ui.Navigation;

public class TabsTests : NavigationTestBase
{
    [Fact]
    public void Renders_A_Tablist_With_One_Tab_Per_Item_In_Their_Order()
    {
        // Act
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.Label, Navigation.TabsLabel));

        // Assert
        cut.Find(".tabs").GetAttribute("data-orientation").Should().Be("horizontal");
        cut.Find(".tabs").GetAttribute("data-variant").Should().Be("default");

        cut.Find("[role=tablist]").GetAttribute("aria-label").Should().Be(Navigation.TabsLabel);
        cut.Find("[role=tablist]").HasAttribute("aria-orientation").Should().BeFalse();

        cut.TabTitles().Should().Equal(Navigation.Tabs.Select(tab => tab.Title));
    }

    [Fact]
    public void Given_No_Value_The_First_Tab_Is_Selected_And_Alone_In_The_Tab_Order()
    {
        // Act
        var cut = RenderTabs();

        // Assert
        cut.Tab(Navigation.Tabs[0]).GetAttribute("aria-selected").Should().Be("true");
        cut.Tab(Navigation.Tabs[0]).GetAttribute("tabindex").Should().Be("0");
        cut.Tab(Navigation.Tabs[0]).GetAttribute("data-state").Should().Be("active");
        cut.Tab(Navigation.Tabs[1]).GetAttribute("aria-selected").Should().Be("false");
        cut.Tab(Navigation.Tabs[1]).GetAttribute("tabindex").Should().Be("-1");
        cut.Tab(Navigation.Tabs[1]).GetAttribute("data-state").Should().Be("inactive");
    }

    [Fact]
    public void Given_No_Value_Only_The_First_Panel_Shows_Its_Content()
    {
        // Act
        var cut = RenderTabs();

        // Assert
        cut.Panel(Navigation.Tabs[0]).HasAttribute("hidden").Should().BeFalse();
        cut.Panel(Navigation.Tabs[0]).TextContent.Trim().Should().Be(Navigation.Tabs[0].Content);
        cut.Panel(Navigation.Tabs[1]).HasAttribute("hidden").Should().BeTrue();
        cut.Panel(Navigation.Tabs[1]).TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Value_The_Tab_It_Names_Is_Selected()
    {
        // Act
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.Value, Navigation.Tabs[2].Value));

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[2].Title);
        cut.Panel(Navigation.Tabs[2]).TextContent.Trim().Should().Be(Navigation.Tabs[2].Content);
    }

    [Fact]
    public void Every_Tab_Controls_Its_Panel_And_Labels_It()
    {
        // Act
        var cut = RenderTabs();
        var tabs = cut.FindAll("[role=tab]");
        var panels = cut.FindAll("[role=tabpanel]");

        // Assert
        tabs.Select(tab => tab.GetAttribute("aria-controls")).Should().Equal(panels.Select(panel => panel.Id));
        panels.Select(panel => panel.GetAttribute("aria-labelledby")).Should().Equal(tabs.Select(tab => tab.Id));
        panels.Select(panel => panel.GetAttribute("tabindex")).Should().AllBe("0");
    }

    [Fact]
    public async Task Given_A_Click_On_Another_Tab_It_Is_Selected_And_ValueChanged_Raised()
    {
        // Arrange
        var changes = new List<string>();
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.ValueChanged, changes.Add));

        // Act
        await cut.Tab(Navigation.Tabs[1]).ClickAsync(new MouseEventArgs());

        // Assert
        changes.Should().Equal(Navigation.Tabs[1].Value);

        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[1].Title);
        cut.Panel(Navigation.Tabs[1]).TextContent.Trim().Should().Be(Navigation.Tabs[1].Content);
    }

    [Fact]
    public async Task Given_A_Click_On_The_Selected_Tab_ValueChanged_Is_Not_Raised()
    {
        // Arrange
        var changes = new List<string>();
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.ValueChanged, changes.Add));

        // Act
        await cut.Tab(Navigation.Tabs[0]).ClickAsync(new MouseEventArgs());

        // Assert
        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ArrowRight_The_Next_Tab_Is_Selected_And_Focused()
    {
        // Arrange
        var changes = new List<string>();
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.ValueChanged, changes.Add));
        var target = cut.Tab(Navigation.Tabs[1]).ReferenceId;

        // Act
        await cut.PressOnTabsAsync("ArrowRight");

        // Assert
        changes.Should().Equal(Navigation.Tabs[1].Value);

        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[1].Title);

        JSInterop.FocusedReferenceId.Should().Be(target);
    }

    [Fact]
    public async Task Given_ArrowLeft_On_The_First_Tab_It_Wraps_To_The_Last()
    {
        // Arrange
        var cut = RenderTabs();
        var target = cut.Tab(Navigation.Tabs[2]).ReferenceId;

        // Act
        await cut.PressOnTabsAsync("ArrowLeft");

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[2].Title);

        JSInterop.FocusedReferenceId.Should().Be(target);
    }

    [Fact]
    public async Task Given_ArrowRight_On_The_Last_Tab_It_Wraps_To_The_First()
    {
        // Arrange
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.Value, Navigation.Tabs[2].Value));

        // Act
        await cut.PressOnTabsAsync("ArrowRight");

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[0].Title);
    }

    [Fact]
    public async Task Given_End_The_Last_Tab_Is_Selected_And_Focused()
    {
        // Arrange
        var cut = RenderTabs();
        var target = cut.Tab(Navigation.Tabs[2]).ReferenceId;

        // Act
        await cut.PressOnTabsAsync("End");

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[2].Title);

        JSInterop.FocusedReferenceId.Should().Be(target);
    }

    [Fact]
    public async Task Given_Home_The_First_Tab_Is_Selected_And_Focused()
    {
        // Arrange
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.Value, Navigation.Tabs[2].Value));
        var target = cut.Tab(Navigation.Tabs[0]).ReferenceId;

        // Act
        await cut.PressOnTabsAsync("Home");

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[0].Title);

        JSInterop.FocusedReferenceId.Should().Be(target);
    }

    [Theory]
    [InlineData("Home")]
    [InlineData("Enter")]
    [InlineData("ArrowDown")]
    public async Task Given_A_Key_That_Moves_Nowhere_Nothing_Changes_Or_Takes_Focus(string key)
    {
        // Arrange
        var changes = new List<string>();
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.ValueChanged, changes.Add));

        // Act
        await cut.PressOnTabsAsync(key);

        // Assert
        changes.Should().BeEmpty();

        JSInterop.FocusCalls.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Disabled_Tab_The_Arrows_Pass_Over_It()
    {
        // Arrange
        var cut = Render<Tabs>(parameters => parameters
            .AddChildContent<TabItem>(item => item.Showing(Navigation.Tabs[0]))
            .AddChildContent<TabItem>(item => item.Showing(Navigation.Tabs[1]).Add(part => part.Disabled, true))
            .AddChildContent<TabItem>(item => item.Showing(Navigation.Tabs[2])));

        // Act
        await cut.PressOnTabsAsync("ArrowRight");

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[2].Title);
    }

    [Fact]
    public void Given_A_Value_Naming_A_Disabled_Tab_The_First_Enabled_Tab_Stands_In()
    {
        // Act
        var cut = Render<Tabs>(parameters => parameters
            .Add(tabs => tabs.Value, Navigation.Tabs[0].Value)
            .AddChildContent<TabItem>(item => item.Showing(Navigation.Tabs[0]).Add(part => part.Disabled, true))
            .AddChildContent<TabItem>(item => item.Showing(Navigation.Tabs[1])));

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[1].Title);
    }

    [Fact]
    public async Task Given_Vertical_The_Tablist_Says_So_And_ArrowDown_Moves()
    {
        // Arrange
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.Orientation, TabsOrientation.Vertical));

        // Act
        await cut.PressOnTabsAsync("ArrowDown");

        // Assert
        cut.Find(".tabs").GetAttribute("data-orientation").Should().Be("vertical");
        cut.Find("[role=tablist]").GetAttribute("aria-orientation").Should().Be("vertical");

        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[1].Title);
    }

    [Fact]
    public async Task Given_Vertical_ArrowUp_On_The_First_Tab_Wraps_To_The_Last()
    {
        // Arrange
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.Orientation, TabsOrientation.Vertical));

        // Act
        await cut.PressOnTabsAsync("ArrowUp");

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[2].Title);
    }

    [Fact]
    public async Task Given_Vertical_ArrowRight_Moves_Nowhere()
    {
        // Arrange
        var changes = new List<string>();

        var cut = RenderTabs(parameters => parameters
            .Add(tabs => tabs.Orientation, TabsOrientation.Vertical)
            .Add(tabs => tabs.ValueChanged, changes.Add));

        // Act
        await cut.PressOnTabsAsync("ArrowRight");

        // Assert
        changes.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Alt")]
    [InlineData("Control")]
    [InlineData("Meta")]
    public async Task Given_Vertical_A_Modifier_With_ArrowDown_Selects_Nothing(string modifier)
    {
        // Arrange
        var changes = new List<string>();

        var cut = RenderTabs(parameters => parameters
            .Add(tabs => tabs.Orientation, TabsOrientation.Vertical)
            .Add(tabs => tabs.ValueChanged, changes.Add));

        // Act
        await cut.SelectedTab().KeyDownAsync(Key.Down.HeldWith(modifier));

        // Assert
        changes.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Tab_Shown_Later_Between_Others_It_Takes_Its_Place_In_The_List()
    {
        // Arrange
        var tabs = Navigation.Tabs;
        var without = TabsAt(tabs[0], null, tabs[2]);
        var with = TabsAt(tabs[0], tabs[1], tabs[2]);
        var cut = Render<Tabs>(parameters => parameters.Add(list => list.ChildContent, without));

        // Act
        cut.Render(parameters => parameters.Add(list => list.ChildContent, with));

        // Assert
        cut.TabTitles().Should().Equal(tabs.Select(tab => tab.Title));
    }

    [Fact]
    public void Given_A_Tab_Shown_Later_Before_The_Selected_One_The_Selected_Panel_Keeps_Its_Content()
    {
        // Arrange
        var tabs = Navigation.Tabs;
        var creations = new List<string>();
        var without = AtPlaces(null, CountedTab(tabs[1], creations), TabOrNothing(tabs[2]));
        var with = AtPlaces(TabOrNothing(tabs[0]), CountedTab(tabs[1], creations), TabOrNothing(tabs[2]));

        var cut = Render<Tabs>(parameters => parameters
            .Add(list => list.Value, tabs[1].Value)
            .Add(list => list.ChildContent, without));

        // Act
        cut.Render(parameters => parameters.Add(list => list.ChildContent, with));

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(tabs[1].Title);
        creations.Should().Equal(tabs[1].Content);
    }

    [Fact]
    public void Given_A_Tab_Before_The_Selected_One_Toggled_Twenty_Times_The_Selected_Panel_Is_Created_Once()
    {
        // Arrange
        var tabs = Navigation.Tabs;
        var creations = new List<string>();
        var without = AtPlaces(null, CountedTab(tabs[1], creations), TabOrNothing(tabs[2]));
        var with = AtPlaces(TabOrNothing(tabs[0]), CountedTab(tabs[1], creations), TabOrNothing(tabs[2]));

        var cut = Render<Tabs>(parameters => parameters
            .Add(list => list.Value, tabs[1].Value)
            .Add(list => list.ChildContent, without));

        // Act
        for (var toggle = 0; toggle < 20; toggle++)
        {
            var content = toggle % 2 == 0 ? with : without;
            cut.Render(parameters => parameters.Add(list => list.ChildContent, content));
        }

        // Assert
        creations.Should().Equal(tabs[1].Content);
    }

    [Fact]
    public void Given_Two_Tabs_Of_One_Value_The_Render_Fails_Naming_The_Value()
    {
        // Arrange
        var tabs = Navigation.Tabs;
        var content = AtPlaces(TabOrNothing(tabs[0]), TabOrNothing(tabs[0]), TabOrNothing(tabs[2]));

        // Act
        var render = () => Render<Tabs>(parameters => parameters.Add(list => list.ChildContent, content));

        // Assert
        render.Should().Throw<InvalidOperationException>().WithMessage($"*share the Value '{tabs[0].Value}'*");
    }

    [Fact]
    public void Given_Keyed_Tabs_In_Reverse_Order_They_Show_So_And_The_Selected_Panel_Keeps_Its_Content()
    {
        // Arrange
        var tabs = Navigation.Tabs;
        var creations = new List<string>();
        var reversed = tabs.Reverse().ToList();

        var cut = Render<Tabs>(parameters => parameters
            .Add(list => list.Value, tabs[0].Value)
            .Add(list => list.ChildContent, KeyedTabs(tabs, tabs[0], creations)));

        // Act
        cut.Render(parameters => parameters.Add(list => list.ChildContent, KeyedTabs(reversed, tabs[0], creations)));

        // Assert
        cut.TabTitles().Should().Equal(reversed.Select(tab => tab.Title));
        cut.Panel(tabs[0]).TextContent.Trim().Should().Be(tabs[0].Content);
        creations.Should().Equal(tabs[0].Content);
    }

    [Fact]
    public void Given_A_Tab_Hidden_Later_It_Leaves_The_List()
    {
        // Arrange
        var tabs = Navigation.Tabs;
        var with = TabsAt(tabs[0], tabs[1], tabs[2]);
        var without = TabsAt(tabs[0], null, tabs[2]);
        var cut = Render<Tabs>(parameters => parameters.Add(list => list.ChildContent, with));

        // Act
        cut.Render(parameters => parameters.Add(list => list.ChildContent, without));

        // Assert
        cut.TabTitles().Should().Equal(tabs[0].Title, tabs[2].Title);
    }

    [Fact]
    public void Given_A_Tab_Without_Panel_Content_The_Render_Fails()
    {
        // Act
        var render = () => Render<Tabs>(parameters => parameters
            .AddChildContent<TabItem>(item => item
                .Add(part => part.Value, Navigation.Tabs[0].Value)
                .Add(part => part.Title, Navigation.Tabs[0].Title)));

        // Assert
        render.Should().Throw<InvalidOperationException>().WithMessage("*needs the panel's content*");
    }

    [Theory]
    [InlineData(TabsVariant.Default, "default")]
    [InlineData(TabsVariant.Line, "line")]
    public void Given_A_Variant_It_Sets_The_Variant_Attribute(TabsVariant variant, string expected)
    {
        // Act
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.Variant, variant));

        // Assert
        cut.Find(".tabs").GetAttribute("data-variant").Should().Be(expected);
    }

    [Fact]
    public void Given_A_New_Value_From_The_Parent_The_Selection_Follows()
    {
        // Arrange
        var cut = RenderTabs();

        // Act
        cut.Render(parameters => parameters.Add(tabs => tabs.Value, Navigation.Tabs[1].Value));

        // Assert
        cut.SelectedTab().TextContent.Trim().Should().Be(Navigation.Tabs[1].Title);
        cut.Panel(Navigation.Tabs[1]).TextContent.Trim().Should().Be(Navigation.Tabs[1].Content);
    }

    [Fact]
    public void Given_Many_Tabs_Every_One_Is_Listed()
    {
        // Act
        var cut = Render<Tabs>(parameters => parameters.WithItems(Navigation.ManyTabs));

        // Assert
        cut.TabTitles().Should().Equal(Navigation.ManyTabs.Select(tab => tab.Title));
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Root()
    {
        // Act
        var cut = RenderTabs(parameters => parameters
            .Add(tabs => tabs.Class, Navigation.ExtraClass)
            .AddUnmatched("data-testid", Navigation.TestId));

        // Assert
        cut.Find(".tabs").ClassList.Should().Equal("tabs", Navigation.ExtraClass);
        cut.Find(".tabs").GetAttribute("data-testid").Should().Be(Navigation.TestId);
    }

    [Theory]
    [InlineData(TabsOrientation.Horizontal, "ArrowLeft", "ArrowRight")]
    [InlineData(TabsOrientation.Vertical, "ArrowUp", "ArrowDown")]
    public void Given_An_Orientation_The_Keys_The_List_Moves_With_Never_Scroll_The_Page(
        TabsOrientation orientation, string previous, string next)
    {
        // Arrange
        var keyboard = JSInterop.SetupModule(PreventedKeys.ModulePath);

        // Act
        var cut = RenderTabs(parameters => parameters.Add(tabs => tabs.Orientation, orientation));

        // Assert
        keyboard.PreventedKeysOn(cut.Find("[role=tablist]").ReferenceId).Should().Equal(previous, next, "Home", "End");
    }

    [Fact]
    public async Task Given_The_Tabs_Go_Away_Their_Keys_Scroll_The_Page_Again()
    {
        // Arrange
        var keyboard = JSInterop.SetupModule(PreventedKeys.ModulePath);
        var cut = RenderTabs();
        var tablist = cut.Find("[role=tablist]").ReferenceId;

        // Act
        await DisposeComponentsAsync();

        // Assert
        keyboard.IsReleased(tablist).Should().BeTrue();
    }

    private static RenderFragment TabsAt(params NavigationTab?[] tabs) =>
        AtPlaces([.. tabs.Select(TabOrNothing)]);

    // A tab as markup writes it, or none at its place
    private static RenderFragment? TabOrNothing(NavigationTab? tab) =>
        tab is null
            ? null
            : builder =>
            {
                builder.OpenComponent<TabItem>(0);
                builder.AddComponentParameter(1, nameof(TabItem.Value), tab.Value);
                builder.AddComponentParameter(2, nameof(TabItem.Title), tab.Title);
                builder.AddComponentParameter(3, nameof(TabItem.ChildContent), Text(tab.Content));
                builder.CloseComponent();
            };

    // A tab whose panel content notes each time it is created
    private static RenderFragment CountedTab(NavigationTab tab, List<string> creations) =>
        builder =>
        {
            builder.OpenComponent<TabItem>(0);
            builder.AddComponentParameter(1, nameof(TabItem.Value), tab.Value);
            builder.AddComponentParameter(2, nameof(TabItem.Title), tab.Title);
            builder.AddComponentParameter(3, nameof(TabItem.ChildContent), CountedText(tab.Content, creations));
            builder.CloseComponent();
        };

    // The tabs as an @foreach with an @key on each writes them; the counted tab's panel notes each creation
    private static RenderFragment KeyedTabs(
        IEnumerable<NavigationTab> tabs, NavigationTab counted, List<string> creations) =>
        builder =>
        {
            foreach (var tab in tabs)
            {
                var content = tab == counted
                    ? CountedText(tab.Content, creations)
                    : Text(tab.Content);

                builder.OpenComponent<TabItem>(0);
                builder.SetKey(tab.Value);
                builder.AddComponentParameter(1, nameof(TabItem.Value), tab.Value);
                builder.AddComponentParameter(2, nameof(TabItem.Title), tab.Title);
                builder.AddComponentParameter(3, nameof(TabItem.ChildContent), content);
                builder.CloseComponent();
            }
        };

    private static RenderFragment CountedText(string text, List<string> creations) =>
        builder =>
        {
            builder.OpenComponent<CountedContent>(0);
            builder.AddComponentParameter(1, nameof(CountedContent.Text), text);
            builder.AddComponentParameter(2, nameof(CountedContent.Created), () => creations.Add(text));
            builder.CloseComponent();
        };
}
