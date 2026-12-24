using AngleSharp.Dom;
using Crawlstone.Components.Shell;
using Crawlstone.Components.Shell.Navigation;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Features.Settings.Pages;
using Crawlstone.Tests.Features.Extraction.Support;
using Crawlstone.Tests.Features.Settings.Support;
using Crawlstone.Tests.Infrastructure.Settings.Support;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Tests.Testing.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Features.Settings.Pages;

public class SettingsPageTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    private readonly BunitContext _bunit = new();

    private string Me => Settings.Administrator;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();

        _bunit.JSInterop.Mode = JSRuntimeMode.Loose;
        _bunit.AddAuthorization().SetAuthorized(Me);
        _bunit.Services.AddSingleton(Host.Services.GetRequiredService<ISettingsEditor>());
        _bunit.Services.AddSingleton(Host.Services.GetRequiredService<ILiveFeed>());
        _bunit.Services.AddSingleton(TimeProvider.System);
        _bunit.Services.AddSingleton<ToastService>();
    }

    private static string Row(string path) => $"[data-path='{path}']";

    [Fact]
    public void Given_A_Section_Its_Settings_Show_With_Their_Defaults()
    {
        // Act
        var cut = Render();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".setting-row").Should().NotBeEmpty());
        cut.Find($"{Row(SampleOptions.DelayPath)} input").GetAttribute("value").Should().Be("250");
        cut.Find($"{Row(SampleOptions.DelayPath)} .setting-default").TextContent.Trim().Should().Be("Default: 250");
    }

    [Fact]
    public void Given_A_Section_The_Trail_Says_Its_Name_Under_The_Same_Heading()
    {
        // Act
        var cut = Render();

        // Assert
        cut.WaitForElement(".settings-nav a[aria-current=page]");
        var section = cut.Find(".settings-nav a[aria-current=page]").TextContent.Trim();
        var header = cut.FindComponent<PageHeader>().Instance;
        (header.Title, header.Crumb).Should().Be(("Settings", section));
    }

    [Fact]
    public void Given_No_Section_The_Step_To_The_First_Moves_No_Focus()
    {
        // Arrange
        var browser = _bunit.JSInterop.SetupModule(ShellLayout.BrowserModulePath);
        var navigation = _bunit.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/settings");
        var cut = _bunit.Render<HeadingFocus>(parameters => parameters
            .Add(focus => focus.RouteData, new RouteData(typeof(SettingsPage), new Dictionary<string, object?>()))
            .AddChildContent<SettingsPage>());
        cut.WaitForElement(".settings-nav a[aria-current=page]");
        var section = new Uri(navigation.Uri).Segments[^1];

        // Act
        cut.Render(parameters => parameters.Add(
            focus => focus.RouteData,
            new RouteData(typeof(SettingsPage), new Dictionary<string, object?> { ["Section"] = section })));

        // Assert
        browser.Invocations.Where(invocation => invocation.Identifier == "focusHeading").Should().ContainSingle();
    }

    [Fact]
    public void Given_No_Section_The_Address_Names_The_One_Shown()
    {
        // Arrange
        var navigation = _bunit.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/settings");

        // Act
        var cut = _bunit.Render<SettingsPage>();

        // Assert
        cut.WaitForElement(".settings-nav a[aria-current=page]");
        var link = cut.Find(".settings-nav a[aria-current=page]").GetAttribute("href");
        new Uri(navigation.Uri).AbsolutePath.Should().Be(link);
        var step = ((Bunit.TestDoubles.BunitNavigationManager)navigation).History.First();
        step.Options.ReplaceHistoryEntry.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Search_Typed_Again_Before_A_Cleared_One_Arrived_The_First_Section_Does_Not_Take_It()
    {
        // Arrange
        var browser = new SlowNavigation("/settings?q=delay");
        _bunit.Services.AddSingleton<NavigationManager>(browser);
        var cut = _bunit.Render<SettingsPage>();
        cut.WaitForElement(".setting-row");
        var search = cut.FindComponent<FilterInput>().Instance.Filter;

        // Act
        await cut.InvokeAsync(() => search!(""));
        await cut.InvokeAsync(() => search!("search"));
        await cut.InvokeAsync(browser.DeliverAll);

        // Assert
        browser.Shown.Should().Be("/settings?q=search");
    }

    // The router hands the page the parameters of a link before FilterAddress hears of it
    [Fact]
    public async Task Given_A_Search_Under_Way_As_Settings_Are_Asked_For_The_First_Section_Is_Named()
    {
        // Arrange
        var first = Host.Services.GetRequiredService<ISettingsEditor>().Sections[0].Name.ToLowerInvariant();
        var browser = new SlowNavigation($"/settings/{first}");
        _bunit.Services.AddSingleton<NavigationManager>(browser);
        IRenderedComponent<SettingsPage>? cut = null;
        browser.LocationChanged += (_, args) =>
        {
            if (args.Location.EndsWith("/settings", StringComparison.Ordinal))
                cut!.Render(parameters => parameters.Add(page => page.Section, null));
        };
        cut = _bunit.Render<SettingsPage>(parameters => parameters.Add(page => page.Section, first));
        cut.WaitForElement(".setting-row");
        await cut.InvokeAsync(() => cut.FindComponent<FilterInput>().Instance.Filter!("delay"));

        // Act
        browser.PressLink("/settings");
        await cut.InvokeAsync(browser.DeliverAll);

        // Assert
        browser.Shown.Should().Be($"/settings/{first}");
    }

    [Fact]
    public void Given_Somebody_Who_Has_Gone_On_The_First_Section_Does_Not_Lead_Back()
    {
        // Arrange
        _bunit.JSInterop.SetupModule(FilterAddress.ModulePath).Setup<bool?>("go", _ => true).SetResult(false);
        var navigation = _bunit.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/settings");

        // Act
        var cut = _bunit.Render<SettingsPage>();

        // Assert
        cut.WaitForElement(".setting-row");
        navigation.Uri.Should().EndWith("/settings");
    }

    [Fact]
    public void Given_A_Search_Over_All_Sections_The_Address_Stays()
    {
        // Arrange
        var navigation = _bunit.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/settings?q=delay");

        // Act
        var cut = _bunit.Render<SettingsPage>();

        // Assert
        cut.WaitForElement(".setting-row");
        navigation.Uri.Should().EndWith("/settings?q=delay");
    }

    [Fact]
    public async Task Given_A_Typed_Value_Saving_Stores_It_And_Offers_The_Reset()
    {
        // Arrange
        var cut = Render();

        // Act
        await Type(cut, SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        await Submit(cut, SampleOptions.DelayPath);

        // Assert
        cut.WaitForAssertion(
            () => cut.Find(Row(SampleOptions.DelayPath)).TextContent.Should().Contain("Reset to default"));
        Runtime.Get(SampleOptions.DelayPath).Value.Should().Be($"{Settings.Delay.Default}");
        Runtime.Get(SampleOptions.DelayPath).ChangedBy.Should().Be(Me);
        cut.Find(Row(SampleOptions.DelayPath)).TextContent.Should().Contain("Saved");
    }

    [Fact]
    public async Task Given_A_Refused_Value_The_Error_Shows_And_The_Input_Stays()
    {
        // Arrange
        var cut = Render();

        // Act
        await Type(cut, SampleOptions.DelayPath, $"{Settings.Delay.Invalid}");
        await Submit(cut, SampleOptions.DelayPath);

        // Assert
        cut.WaitForAssertion(() => cut.Find($"{Row(SampleOptions.DelayPath)} [role=alert]"));
        cut.Find($"{Row(SampleOptions.DelayPath)} input").GetAttribute("value")
            .Should().Be($"{Settings.Delay.Invalid}");
    }

    [Fact]
    public async Task Given_A_Change_Meanwhile_The_Draft_Stays_And_A_Second_Save_Overwrites()
    {
        // Arrange
        var cut = Render();
        await Type(cut, SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        var version = Runtime.Get(SampleOptions.DelayPath).Version;
        await Runtime.ChangeAsync(
            SampleOptions.DelayPath, $"{Settings.Delay.Updated}", version, OtherAdministrator, Ct);

        // Act
        await Submit(cut, SampleOptions.DelayPath);
        cut.WaitForAssertion(() => cut.Find(".setting-elsewhere"));
        var kept = cut.Find($"{Row(SampleOptions.DelayPath)} input").GetAttribute("value");
        var theirs = Runtime.Get(SampleOptions.DelayPath).Value;
        cut.WaitForAssertion(
            () => cut.FindAll($"{Row(SampleOptions.DelayPath)} [aria-busy]").Should().BeEmpty(), Timeouts.Render);
        await Submit(cut, SampleOptions.DelayPath);

        // Assert
        kept.Should().Be($"{Settings.Delay.Default}");
        theirs.Should().Be($"{Settings.Delay.Updated}");
        cut.WaitForAssertion(
            () => Runtime.Get(SampleOptions.DelayPath).Value.Should().Be($"{Settings.Delay.Default}"));
    }

    [Fact]
    public async Task Given_A_Secret_Saving_It_Never_Shows_It_Again()
    {
        // Arrange
        var cut = Render();

        // Act
        await Click(cut, SampleOptions.ApiKeyPath, "Set value");
        await Type(cut, SampleOptions.ApiKeyPath, Settings.Secret);
        await Submit(cut, SampleOptions.ApiKeyPath);

        // Assert
        cut.WaitForAssertion(() => cut.Find(Row(SampleOptions.ApiKeyPath)).TextContent.Should().Contain("Replace"));
        cut.Markup.Should().NotContain(Settings.Secret);
        cut.FindAll($"{Row(SampleOptions.ApiKeyPath)} input").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Stored_Secret_Resetting_It_Asks_First()
    {
        // Arrange
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);
        var cut = Render();

        // Act
        await Click(cut, SampleOptions.ApiKeyPath, "Remove");
        var whileAsked = Runtime.Get(SampleOptions.ApiKeyPath).IsOverridden;
        await cut.InvokeAsync(() => cut.Find("dialog[data-state=open] .setting-confirm").Click());

        // Assert
        whileAsked.Should().BeTrue();
        cut.WaitForAssertion(() => Runtime.Get(SampleOptions.ApiKeyPath).IsOverridden.Should().BeFalse());
    }

    [Fact]
    public async Task Given_An_Overridden_Value_Reset_Brings_The_Default_Back()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        var cut = Render();

        // Act
        await Click(cut, SampleOptions.DelayPath, "Reset to default");

        // Assert
        cut.WaitForAssertion(
            () => cut.Find($"{Row(SampleOptions.DelayPath)} input").GetAttribute("value").Should().Be("250"));
    }

    [Fact]
    public async Task Given_A_Switch_Toggling_It_Saves()
    {
        // Arrange
        var cut = Render();

        // Act
        cut.WaitForAssertion(() => cut.Find($"{Row(SampleOptions.EnabledPath)} [role=switch]"));
        await cut.InvokeAsync(() => cut.Find($"{Row(SampleOptions.EnabledPath)} [role=switch]").Click());

        // Assert
        cut.WaitForAssertion(() => Runtime.Get(SampleOptions.EnabledPath).Value.Should().Be("false"));
    }

    [Fact]
    public void Given_A_Search_Matching_Settings_Of_Every_Section_Show()
    {
        // Arrange
        _bunit.Services.GetRequiredService<NavigationManager>().NavigateTo("/settings?q=between%20two%20samples");

        // Act
        var cut = Render();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".setting-row").Should().ContainSingle());
        cut.Find(".setting-row").GetAttribute("data-path").Should().Be(SampleOptions.DelayPath);
    }

    [Fact]
    public void Given_A_Search_Without_A_Match_It_Offers_To_Clear_It()
    {
        // Arrange
        _bunit.Services.GetRequiredService<NavigationManager>().NavigateTo("/settings?q=nothing-like-this");

        // Act
        var cut = Render();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No setting matches"));
        cut.Find(".empty-state button").TextContent.Trim().Should().Be("Clear search");
    }

    [Fact]
    public async Task Given_A_Model_Its_Test_Shows_What_It_Found_Until_A_Setting_Of_The_Section_Changes()
    {
        // Arrange
        Fixture.Site.Host("127.0.0.1").Answer(ModelSite.ChatPath, ModelSite.Answer("""{"color":"green"}"""));
        await ChangeAsync("Llm:BaseUrl", $"http://127.0.0.1:{Fixture.Site.Port}/v1");
        await ChangeAsync("Llm:Model", "stand-in");
        var cut = Render("llm");
        cut.WaitForAssertion(() => cut.Find(".setting-test button"));

        // Act
        await cut.InvokeAsync(() => cut.Find(".setting-test button").Click());
        cut.WaitForAssertion(() => cut.Find(".setting-test-result").TextContent.Trim().Should().NotBeEmpty());
        var found = cut.Find(".setting-test-result").TextContent.Trim();
        await ChangeAsync("Llm:Temperature", "0.5");

        // Assert
        found.Should().StartWith("stand-in answered in ");
        cut.WaitForAssertion(() => cut.Find(".setting-test-result").TextContent.Trim().Should().BeEmpty());
    }

    [Fact]
    public async Task Given_Unsaved_Input_In_Another_Row_The_Test_Of_The_Section_Is_Off_Until_It_Is_Dropped()
    {
        // Arrange
        await ChangeAsync("Llm:BaseUrl", $"http://127.0.0.1:{Fixture.Site.Port}/v1");
        await ChangeAsync("Llm:Model", "stand-in");
        var cut = Render("llm");
        cut.WaitForAssertion(() => cut.Find(".setting-test button"));

        // Act
        await Type(cut, "Llm:BaseUrl", "http://127.0.0.1:1/v1");
        var whileTyping = cut.Find(".setting-test button").HasAttribute("disabled");
        await Click(cut, "Llm:BaseUrl", "Cancel");

        // Assert
        whileTyping.Should().BeTrue();
        cut.Find(".setting-test button").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Given_An_Unknown_Section_It_Says_So()
    {
        // Act
        var cut = Render("nowhere");

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("There is no such settings section."));
    }

    [Fact]
    public async Task Given_The_Signing_Secret_A_Rotation_Shows_The_New_One_Once()
    {
        // Arrange
        var cut = Render("webhooks");

        // Act
        await Click(cut, WebhookSecret.Path, "Rotate secret");
        await cut.InvokeAsync(() => cut.Find("dialog[data-state=open] .setting-confirm").Click());
        cut.WaitForAssertion(() => cut.Find("dialog[data-state=open] code"));
        var shown = cut.Find("dialog[data-state=open] code").TextContent.Trim();
        await cut.InvokeAsync(() => cut.FindAll("dialog[data-state=open] button")
            .First(button => button.TextContent.Trim() == "Copy")
            .Click());
        cut.WaitForAssertion(() => cut.Find(".new-secret-status").TextContent.Should().NotBeEmpty());
        await cut.InvokeAsync(() => cut.FindAll("button")
            .First(button => button.TextContent.Trim() == "I have stored it")
            .Click());

        // Assert
        shown.Should().HaveLength(64);
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain(shown));
        Runtime.Get(WebhookSecret.Path).ChangedBy.Should().Be(Me);
    }

    [Fact]
    public async Task Given_A_Change_From_Elsewhere_The_Page_Shows_It()
    {
        // Arrange
        var cut = Render();
        cut.WaitForAssertion(() => cut.Find($"{Row(SampleOptions.DelayPath)} input"));

        // Act
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Assert
        cut.WaitForAssertion(
            () => cut.Find($"{Row(SampleOptions.DelayPath)} input").GetAttribute("value")
                .Should().Be($"{Settings.Delay.Default}"),
            Timeouts.Projection);
    }

    public override async ValueTask DisposeAsync()
    {
        await _bunit.DisposeAsync();
        await base.DisposeAsync();
    }

    private IRenderedComponent<SettingsPage> Render(string section = SampleOptions.Name) =>
        _bunit.Render<SettingsPage>(parameters => parameters.Add(page => page.Section, section));

    private static async Task Type(IRenderedComponent<SettingsPage> cut, string path, string value)
    {
        cut.WaitForAssertion(() => cut.Find($"{Row(path)} input"));
        await cut.InvokeAsync(() => cut.Find($"{Row(path)} input").Input(value));
    }

    private static async Task Submit(IRenderedComponent<SettingsPage> cut, string path) =>
        await cut.InvokeAsync(() => cut.Find($"{Row(path)} form").Submit());

    private static async Task Click(IRenderedComponent<SettingsPage> cut, string path, string text)
    {
        cut.WaitForAssertion(() => Button(cut, path, text).Should().NotBeNull());
        await cut.InvokeAsync(() => Button(cut, path, text)!.Click());
    }

    private static IElement? Button(IRenderedComponent<SettingsPage> cut, string path, string text) =>
        cut.FindAll($"{Row(path)} button")
            .FirstOrDefault(button => button.TextContent.Trim().StartsWith(text, StringComparison.Ordinal));
}
