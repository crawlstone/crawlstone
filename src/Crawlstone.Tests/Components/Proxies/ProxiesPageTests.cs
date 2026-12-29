using Crawlstone.Components.Proxies;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.Storage;
using Crawlstone.Proxies.Browser;
using Crawlstone.Tests.Components.Proxies.Support;
using Crawlstone.Tests.Testing.Components;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Overlays.Menus;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Proxies;

public class ProxiesPageTests : ProxyPageTestBase
{
    private ProxyHealth Working => new(Guid.Empty)
    {
        Successes = 4,
        LastUsedAt = Clock.GetUtcNow(),
        Hours = [new ProxyHour(Clock.GetUtcNow().AddHours(-1), 4, 1)]
    };

    private ProxyHealth Resting => new(Guid.Empty)
    {
        Failures = 3,
        FailuresInARow = 3,
        LastError = ProxyHealth.WrongPassword,
        RestUntil = Clock.GetUtcNow().AddHours(1)
    };

    [Fact]
    public void Given_Proxies_Still_Loading_It_Shows_Skeleton_Rows()
    {
        // Arrange
        Proxies.Held = new TaskCompletionSource().Task;

        // Act
        var cut = Render<ProxiesPage>();

        // Assert
        cut.Find("table").GetAttribute("aria-busy").Should().Be("true");
    }

    [Fact]
    public void Given_No_Proxy_It_Says_So_And_Offers_To_Add_One()
    {
        // Act
        var cut = Render<ProxiesPage>();

        // Assert
        cut.Find(".empty-state").TextContent.Should().Contain("No proxies yet.");
        cut.Find(".empty-state").TextContent.Should().Contain("Add proxy");
    }

    [Fact]
    public async Task Given_A_List_That_Cannot_Be_Read_It_Says_So_And_Tries_Again()
    {
        // Arrange
        Proxies.Failure = new InvalidOperationException("The database is away");
        var cut = Render<ProxiesPage>();
        var shown = cut.Find(".empty-state").TextContent;
        Proxies.Failure = null;
        Proxies.States.Add(Proxy(1));

        // Act
        await cut.Find(".empty-state button").ClickAsync();

        // Assert
        shown.Should().Contain("The proxies couldn't be loaded.");
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
    }

    [Fact]
    public void Given_Proxies_Each_State_Has_Its_Words()
    {
        // Arrange
        Proxies.States.AddRange(
        [
            Proxy(1),
            Proxy(2, Working),
            Proxy(3, Resting),
            Proxy(4, Working, isEnabled: false)
        ]);

        // Act
        var cut = Render<ProxiesPage>();

        // Assert
        cut.WaitForAssertion(
            () => cut.FindAll("tbody .status-dot").Select(dot => dot.TextContent.Trim())
                .Should().Equal("Not tested yet", "Available", "Resting", "Disabled"),
            Timeouts.Render);

        cut.Markup.Should().Contain("4 of 5 worked");
        cut.Markup.Should().Contain("1 of 4 not tested yet");
        cut.Markup.Should().Contain(ProxyHealth.WrongPassword);
    }

    [Fact]
    public void Given_Numbered_Names_Nine_Stands_Before_Ten()
    {
        // Arrange
        Proxies.States.AddRange([Proxy(10), Proxy(9)]);

        // Act
        var cut = Render<ProxiesPage>();

        // Assert
        cut.WaitForAssertion(
            () => cut.FindAll(".proxy-open").Select(row => row.TextContent.Trim()).Should().Equal("Proxy 9", "Proxy 10"),
            Timeouts.Render);
    }

    [Fact]
    public void Given_A_Proxy_With_A_Password_Neither_It_Nor_Its_Id_Is_In_The_Page()
    {
        // Arrange
        Proxies.States.Add(Proxy(7, Working));

        // Act
        var cut = Render<ProxiesPage>();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
        cut.Markup.Should().NotContain(Ciphertext);
        cut.Markup.Should().NotContain(Proxies.States[0].Proxy.Id.ToString());
    }

    [Theory]
    [InlineData("state=nottested", "Proxy 1")]
    [InlineData("state=Available", "Proxy 2")]
    [InlineData("q=proxy2.example", "Proxy 2")]
    [InlineData("q=PROXY%201", "Proxy 1")]
    public void Given_A_Filter_In_The_Address_Only_Its_Proxies_Show(string query, string name)
    {
        // Arrange
        Proxies.States.AddRange([Proxy(1), Proxy(2, Working)]);
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/proxies?{query}");

        // Act
        var cut = Render<ProxiesPage>();

        // Assert
        cut.WaitForAssertion(
            () => cut.FindAll(".proxy-open").Select(row => row.TextContent.Trim()).Should().Equal(name),
            Timeouts.Render);
    }

    [Fact]
    public async Task Given_Filters_Without_A_Match_They_Can_Be_Cleared()
    {
        // Arrange
        Proxies.States.Add(Proxy(1));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/proxies?q=nowhere");
        var script = JSInterop.SetupModule(ProxiesScript.ModulePath);
        script.SetupVoid("focusSearch", _ => true).SetVoidResult();
        var cut = Render<ProxiesPage>();

        // Act
        await cut.Find(".empty-state button").ClickAsync();

        // Assert
        navigation.Uri.Should().EndWith("/proxies");
        script.VerifyInvoke("focusSearch");
    }

    [Fact]
    public async Task Given_Filters_Just_Cleared_The_Next_One_Does_Not_Bring_Them_Back()
    {
        // Arrange
        var browser = new SlowNavigation("/proxies?state=resting");
        Services.AddSingleton<NavigationManager>(browser);
        Proxies.States.Add(Proxy(1));
        JSInterop.SetupModule(ProxiesScript.ModulePath).SetupVoid("focusSearch", _ => true).SetVoidResult();
        var cut = Render<ProxiesPage>();
        var next = cut.FindComponent<FilterInput>().Instance;
        await cut.FindAll("button").First(button => button.TextContent.Trim() == "Clear filters").ClickAsync();

        // Act
        await cut.InvokeAsync(() => next.Filter!("vienna"));
        await cut.InvokeAsync(browser.DeliverAll);

        // Assert
        browser.Shown.Should().Be("/proxies?q=vienna");
    }

    [Fact]
    public void Given_Proxies_Switched_Off_It_Says_So()
    {
        // Arrange
        Settings.Use = ProxyPolicy.Never;

        // Act
        var cut = Render<ProxiesPage>();

        // Assert
        cut.Markup.Should().Contain("No page goes through a proxy.");
    }

    [Fact]
    public void Given_A_Change_Elsewhere_The_List_Follows()
    {
        // Arrange
        var cut = Render<ProxiesPage>();
        Proxies.States.Add(Proxy(1));

        // Act
        Feed.Publish(new LiveUpdate(ProxyTopics.Proxies));
        Clock.Advance(TimeSpan.FromSeconds(1));

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
    }

    [Fact]
    public async Task Given_A_Test_From_The_Menu_Its_Outcome_Is_Told()
    {
        // Arrange
        Proxies.States.Add(Proxy(1));
        Proxies.Outcome = new ProxyTest(ProxyTestOutcome.Failed, "It hung up", TimeSpan.FromSeconds(1));
        var cut = Render<ProxiesPage>();

        // Act
        await ChooseAsync(cut, "Test");

        // Assert
        Toasts.Toasts.Select(toast => toast.Description).Should().Equal("Proxy 1: It hung up");
    }

    [Theory]
    [InlineData(true, "Disable", "disable")]
    [InlineData(false, "Enable", "enable")]
    public async Task Given_A_Proxy_The_Menu_Switches_It(bool isEnabled, string action, string asked)
    {
        // Arrange
        Proxies.States.Add(Proxy(1, isEnabled: isEnabled));
        var cut = Render<ProxiesPage>();

        // Act
        await ChooseAsync(cut, action);

        // Assert
        Proxies.Asked.Should().Equal($"{asked} by {Member}");
    }

    [Fact]
    public async Task Given_A_Refused_Change_The_Reason_Is_Told()
    {
        // Arrange
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
        Proxies.Failure = new CrawlstoneException(new CrawlstoneError(ErrorCode.NotFound, "There is no such proxy."));

        // Act
        await ChooseAsync(cut, "Disable");

        // Assert
        Toasts.Toasts.Select(toast => toast.Description).Should().Equal("There is no such proxy.");
    }

    [Fact]
    public async Task Given_A_Removal_It_Is_Confirmed_With_Its_Effect()
    {
        // Arrange
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        await ChooseAsync(cut, "Remove");
        var asked = cut.Find("dialog[data-state=open]").TextContent;

        // Act
        await cut.FindAll("dialog[data-state=open] button")
            .Single(button => button.TextContent.Trim() == "Remove proxy")
            .ClickAsync();

        // Assert
        asked.Should().Contain("Remove Proxy 1?");
        asked.Should().Contain("You can't undo this.");
        Proxies.Asked.Should().Equal($"remove by {Member}");
    }

    [Theory]
    [InlineData("Disable")]
    [InlineData("Remove")]
    public async Task Given_A_Row_Sorted_In_Above_An_Open_Menu_It_Still_Acts_On_Its_Proxy(string action)
    {
        // Arrange
        Proxies.States.Add(Proxy(2));
        var cut = Render<ProxiesPage>();
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
        await cut.Find("tbody button[aria-label='Actions for Proxy 2']").ClickAsync();
        var open = cut.FindComponent<DropdownMenu>();

        Proxies.States.Add(Proxy(1));
        Feed.Publish(new LiveUpdate(ProxyTopics.Proxies));
        Clock.Advance(TimeSpan.FromSeconds(1));
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().HaveCount(2), Timeouts.Render);

        // Act
        var chosen = open.Instance.Items.OfType<DropdownMenuItem>().Single(item => item.Text == action);
        await cut.InvokeAsync(() => chosen.OnSelect.InvokeAsync());

        if (action == "Remove") await ConfirmRemovalAsync(cut);

        // Assert
        Proxies.Targets.Should().Equal(Proxy(2).Proxy.Id);
    }

    [Fact]
    public async Task Given_A_Test_Result_While_A_Menu_Is_Open_The_Menu_Stays()
    {
        // Arrange
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
        await cut.Find("tbody button[aria-label^='Actions']").ClickAsync();
        var open = cut.FindComponent<DropdownMenu>().Instance;

        // Act
        Proxies.States[0] = Proxy(1, Working);
        Feed.Publish(new LiveUpdate(ProxyTopics.Proxies));
        Clock.Advance(TimeSpan.FromSeconds(1));
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("4 of 5 worked"), Timeouts.Render);

        // Assert
        cut.FindComponent<DropdownMenu>().Instance.Should().BeSameAs(open);
    }

    [Fact]
    public async Task Given_A_Test_Run_From_The_Sheet_The_Sheet_Shows_Its_Result()
    {
        // Arrange
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
        await cut.Find(".proxy-open").ClickAsync();
        var check = new ProxyCheck(Clock.GetUtcNow(), false, "It hung up", TimeSpan.FromSeconds(1));
        Proxies.States[0] = Proxy(1, new ProxyHealth(Guid.Empty) { LastCheck = check });

        // Act
        await cut.FindAll("dialog[data-state=open] button")
            .Single(button => button.TextContent.Trim() == "Test")
            .ClickAsync();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".proxy-check").TextContent.Should().Contain("It hung up"), Timeouts.Render);
    }

    [Fact]
    public async Task Given_The_Open_Proxy_Removed_Elsewhere_The_Sheet_Says_So()
    {
        // Arrange
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
        await cut.Find(".proxy-open").ClickAsync();

        // Act
        Proxies.States.Clear();
        Feed.Publish(new LiveUpdate(ProxyTopics.Proxies));
        Clock.Advance(TimeSpan.FromSeconds(1));

        // Assert
        cut.WaitForAssertion(
            () => cut.Find("dialog[data-state=open] [role=alert]").TextContent.Should().Contain("was removed"),
            Timeouts.Render);
    }

    [Fact]
    public async Task Given_A_Removal_That_Ends_The_Question_About_Another_Proxy_Stays()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        Proxies.States.AddRange([Proxy(1), Proxy(2)]);
        Proxies.HeldAnswer = answer.Task;
        var cut = Render<ProxiesPage>();
        await ChooseAsync(cut, "Remove");
        var removing = ConfirmRemovalAsync(cut);
        await cut.FindAll("dialog[data-state=open] button")
            .Single(button => button.TextContent.Trim() == "Cancel")
            .ClickAsync();
        await ChooseAsync(cut, "Remove", "Proxy 2");
        var isBusy = cut.FindAll("dialog[data-state=open] button[aria-busy=true]").Count > 0;

        // Act
        answer.SetResult();
        await removing.WaitAsync(Ct);

        // Assert
        isBusy.Should().BeFalse();
        cut.Find("dialog[data-state=open]").TextContent.Should().Contain("Remove Proxy 2?");
        Proxies.Targets.Should().Equal(Proxy(1).Proxy.Id);
    }

    [Theory]
    [InlineData("Test", "The proxy wasn't tested")]
    [InlineData("Disable", "The proxy wasn't disabled")]
    public async Task Given_An_Unexpected_Failure_It_Is_Told_And_Logged_By_Its_Type(string action, string title)
    {
        // Arrange
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
        Proxies.Failure = new InvalidOperationException("secret-word");

        // Act
        await ChooseAsync(cut, action);

        // Assert
        Toasts.Toasts.Select(toast => toast.Title).Should().Equal(title);
        Logs.Lines.Should().Contain(line => line.Contains(title) && line.Contains(nameof(InvalidOperationException)));
        Logs.Text.Should().NotContain("secret-word");
    }

    [Fact]
    public async Task Given_A_Refused_Save_And_A_Slow_List_The_Change_Still_Takes_The_Focus()
    {
        // Arrange
        var list = new TaskCompletionSource();
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().ContainSingle(), Timeouts.Render);
        await cut.Find(".proxy-open").ClickAsync();
        Proxies.Theirs = Proxy(1).Proxy with { Country = "DE" };
        Proxies.Held = list.Task;
        var saving = cut.Find("#proxy-form").SubmitAsync();
        list.SetResult();
        await saving.WaitAsync(Ct);

        // Act
        await cut.Find("#proxy-form").SubmitAsync();

        // Assert
        JSInterop.FocusCalls.Should().NotBeEmpty();
        Proxies.Saved.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Removal_That_Ends_With_The_Page_The_Next_One_Says_So()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        Proxies.HeldAnswer = answer.Task;
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        await ChooseAsync(cut, "Remove");
        var removing = ConfirmRemovalAsync(cut);
        await DisposeComponentsAsync();

        // Act
        answer.SetException(new InvalidOperationException("The operation was canceled."));
        await removing.WaitAsync(Ct);

        // Assert
        Toasts.Toasts.Select(toast => toast.Title).Should().Equal("The proxy wasn't removed");
    }

    [Fact]
    public async Task Given_A_Test_That_Ends_With_The_Page_Nobody_Hears_Of_It()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        Proxies.HeldAnswer = answer.Task;
        Proxies.States.Add(Proxy(1));
        var cut = Render<ProxiesPage>();
        var testing = ChooseAsync(cut, "Test");
        // Its two clicks may take a while, and the second finds nothing once the page is gone
        cut.WaitForAssertion(() => Proxies.Asked.Should().Equal("test"), Timeouts.Render);
        await DisposeComponentsAsync();

        // Act
        answer.SetException(new InvalidOperationException("The operation was canceled."));
        await testing.WaitAsync(Ct);

        // Assert
        Toasts.Toasts.Should().BeEmpty();
    }

    private static Task ConfirmRemovalAsync(IRenderedComponent<ProxiesPage> cut) =>
        cut
            .FindAll("dialog[data-state=open] button")
            .Single(button => button.TextContent.Trim() == "Remove proxy")
            .ClickAsync();

    private static async Task ChooseAsync(
        IRenderedComponent<ProxiesPage> cut, string action, string proxy = "Proxy 1")
    {
        cut.WaitForAssertion(() => cut.FindAll(".proxy-open").Should().NotBeEmpty(), Timeouts.Render);
        await cut.Find($"tbody button[aria-label='Actions for {proxy}']").ClickAsync();

        var row = cut.Find($"tbody tr:has(button[aria-label='Actions for {proxy}'])");
        var item = row.QuerySelectorAll("[role=menuitem]").Single(found => found.TextContent.Trim() == action);
        await item.ClickAsync();
    }
}
