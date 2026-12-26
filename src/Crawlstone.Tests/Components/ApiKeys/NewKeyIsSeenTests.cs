using AngleSharp.Dom;
using Crawlstone.Components.ApiKeys;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Tests.Components.ApiKeys.Support;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Overlays.Dialogs;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.ApiKeys;

// A key that was made stays on screen until it was stored, whatever is clicked, pressed or left meanwhile. Over a
// slow line the browser still sends what it was showing before, so these call the handlers of buttons that are gone
public class NewKeyIsSeenTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Second_Submit_After_The_First_Came_Through_Nothing_More_Changes(bool rotates)
    {
        // Arrange
        var cut = await OpenAsync(rotates);
        var submit = cut.LateSubmit();
        await cut.SubmitAsync();
        var secret = await SecretAsync(cut);

        // Act
        await cut.InvokeAsync(submit);
        var keys = await Keys.ListAsync(Ct);

        // Assert
        cut.Secret().Should().Be(secret);
        keys.Should().ContainSingle();
        keys[0].Key.Hash.Should().Be(ApiKeySecret.Parse(secret)!.Hash);
    }

    [Fact]
    public async Task Given_A_Second_Submit_With_A_Refused_Limit_No_Field_That_Is_Gone_Takes_Focus()
    {
        // Arrange
        var cut = await OpenAsync(rotates: false);
        var submit = cut.LateSubmit();
        var type = cut.FindComponents<Input>()[1].Instance.ValueChanged;
        await cut.SubmitAsync();
        await SecretAsync(cut);

        // Act
        await cut.InvokeAsync(() => type.InvokeAsync("many"));
        await cut.InvokeAsync(submit);

        // Assert
        JSInterop.FocusCalls.Should().ContainSingle("only the copy button took focus");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Browser_That_Closes_The_Dialog_While_The_Change_Runs_The_Key_Still_Shows(bool rotates)
    {
        // Arrange
        var cut = await OpenAsync(rotates);
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = cut.SubmitAsync();

        // Act
        await cut.CloseDialogAsync();
        await held.ReleaseAsync(Ct);
        await change;

        // Assert
        var secret = await SecretAsync(cut);
        secret.Should().StartWith(ApiKeySecret.Prefix);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Late_Cancel_While_The_Change_Runs_The_Key_Still_Shows(bool rotates)
    {
        // Arrange
        var cut = await OpenAsync(rotates);
        var cancel = cut.LateClick("Cancel");
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = cut.SubmitAsync();

        // Act
        await cut.InvokeAsync(cancel);
        await held.ReleaseAsync(Ct);
        await change;

        // Assert
        var secret = await SecretAsync(cut);
        secret.Should().StartWith(ApiKeySecret.Prefix);
        cut.FindComponent<Dialog>().Instance.Open.Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Late_Cancel_After_The_Key_Was_Made_It_Stays_On_Screen(bool rotates)
    {
        // Arrange
        var cut = await OpenAsync(rotates);
        var cancel = cut.LateClick("Cancel");
        await cut.SubmitAsync();
        await SecretAsync(cut);

        // Act
        await cut.InvokeAsync(cancel);

        // Assert
        cut.FindComponent<Dialog>().Instance.Open.Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Submit_After_Cancel_Nothing_Changes(bool rotates)
    {
        // Arrange
        var cut = await OpenAsync(rotates);
        var submit = cut.LateSubmit();
        var before = await Keys.ListAsync(Ct);
        await cut.ClickAsync("Cancel");

        // Act
        await cut.InvokeAsync(submit);
        var after = await Keys.ListAsync(Ct);

        // Assert
        after.Select(key => key.Key.Hash).Should().Equal(before.Select(key => key.Key.Hash));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Browser_That_Does_Not_Answer_No_Key_Is_Made_Until_It_Does(bool rotates)
    {
        // Arrange
        var answer = JSInterop.SetupVoid("Date.now");
        var cut = await OpenAsync(rotates);
        var before = await Keys.ListAsync(Ct);

        // Act
        var change = cut.SubmitAsync();
        var meanwhile = await Keys.ListAsync(Ct);
        answer.SetVoidResult();
        await change;

        // Assert
        meanwhile.Select(key => key.Key.Hash).Should().Equal(before.Select(key => key.Key.Hash));
        cut.Secret().Should().StartWith(ApiKeySecret.Prefix);
    }

    [Fact]
    public async Task Given_A_Limit_Typed_After_The_Submit_The_Key_Takes_The_Submitted_One()
    {
        // Arrange
        var answer = JSInterop.SetupVoid("Date.now");
        var cut = await OpenAsync(rotates: false);
        await cut.TypeAsync(1, $"{Key.Limit.Default}");

        // Act
        var change = cut.SubmitAsync();
        await cut.TypeAsync(1, "many");
        answer.SetVoidResult();
        await change;
        var keys = await Keys.ListAsync(Ct);

        // Assert
        keys.Should().ContainSingle();
        keys[0].Key.RequestsPerMinute.Should().Be(Key.Limit.Default);
    }

    [Fact]
    public async Task Given_A_Browser_That_Never_Answers_The_Dialog_Says_So_And_No_Key_Is_Made()
    {
        // Arrange
        var answer = JSInterop.SetupVoid("Date.now");
        var cut = await OpenAsync(rotates: false);

        // Act
        var change = cut.SubmitAsync();
        answer.SetException(new TaskCanceledException());
        await change;
        var keys = await Keys.ListAsync(Ct);

        // Assert
        cut.Dialog().Should().Contain("The browser didn't answer, so no key was made.");
        keys.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Dialog_The_Browser_Closed_While_The_Change_Runs_Another_Cannot_Take_Its_Place()
    {
        // Arrange
        var cut = await OpenAsync(rotates: true);
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = cut.SubmitAsync();
        await cut.CloseDialogAsync();

        // Act
        await cut.ClickAsync("Issue key");
        await held.ReleaseAsync(Ct);
        await change;

        // Assert
        var secret = await SecretAsync(cut);
        secret.Should().StartWith(ApiKeySecret.Prefix);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_No_Copy_Was_Tried_The_Key_Cannot_Be_Called_Stored(bool rotates)
    {
        // Arrange
        var cut = await OpenAsync(rotates);
        await cut.SubmitAsync();
        await SecretAsync(cut);

        // Act
        var stored = cut.ButtonOf("I have stored it");

        // Assert
        stored.IsDisabled().Should().BeTrue();
        cut.Dialog().Should().Contain("Copy the key, then choose \"I have stored it\".");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Copy_Was_Tried_The_Key_Can_Be_Called_Stored_Whether_It_Worked_Or_Not(bool works)
    {
        // Arrange
        JSInterop.Mode = JSRuntimeMode.Loose;
        var clipboard = JSInterop.SetupModule("./_content/Crawlstone.Ui/js/clipboard.js");
        clipboard.Setup<bool>("writeText", _ => true).SetResult(works);
        var cut = await OpenAsync(rotates: true);
        await cut.SubmitAsync();
        await SecretAsync(cut);

        // Act
        await cut.ClickAsync("Copy");

        // Assert
        cut.ButtonOf("I have stored it").IsDisabled().Should().BeFalse();
    }

    [Fact]
    public async Task Given_The_Key_Was_Selected_And_Copied_By_Hand_It_Can_Be_Called_Stored()
    {
        // Arrange
        var cut = await OpenAsync(rotates: true);
        await cut.SubmitAsync();
        await SecretAsync(cut);

        // Act
        await cut.Find(".key-secret-value").TriggerEventAsync("oncopy", new ClipboardEventArgs());

        // Assert
        cut.ButtonOf("I have stored it").IsDisabled().Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_The_Key_On_Screen_A_Navigation_Is_Held_And_Asks_For_The_Copy(bool rotates)
    {
        // Arrange
        var cut = await OpenAsync(rotates);
        await cut.SubmitAsync();
        await SecretAsync(cut);
        var navigation = Services.GetRequiredService<NavigationManager>();
        var before = navigation.Uri;

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo("/jobs"));

        // Assert
        navigation.Uri.Should().Be(before);
        cut.FindAll(".key-secret-held[role=alert]").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Change_Under_Way_A_Navigation_Is_Held()
    {
        // Arrange
        var cut = await OpenAsync(rotates: true);
        await using var held = await KeyTableLock.TakeAsync(Store, Ct);
        var change = cut.SubmitAsync();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var before = navigation.Uri;

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo("/jobs"));
        await held.ReleaseAsync(Ct);
        await change;

        // Assert
        navigation.Uri.Should().Be(before);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Asks_Before_A_Reload_From_The_Moment_A_Key_Could_Be_Made_Until_It_Was_Stored(bool rotates)
    {
        // Arrange
        var cut = await OpenAsync(rotates);
        var asksBefore = AsksBeforeAReload(cut);
        await cut.SubmitAsync();
        await SecretAsync(cut);
        await cut.ClickAsync("Copy");

        // Act
        await cut.ClickAsync("I have stored it");
        await cut.CloseDialogAsync();

        // Assert
        asksBefore.Should().BeTrue();
        AsksBeforeAReload(cut).Should().BeFalse();
    }

    private static bool AsksBeforeAReload(IRenderedComponent<ApiKeysPage> cut) =>
        cut.FindComponent<NavigationLock>().Instance.ConfirmExternalNavigation;

    private async Task<IRenderedComponent<ApiKeysPage>> OpenAsync(bool rotates)
    {
        if (rotates)
        {
            await IssueAsync();
            var list = await RenderListAsync();
            await list.ChooseAsync("Rotate key");
            return list;
        }

        var empty = await RenderEmptyAsync();
        await empty.ClickAsync("Issue key");
        await empty.TypeAsync(0, Key.Name);
        return empty;
    }

    private static async Task<string> SecretAsync(IRenderedComponent<ApiKeysPage> cut)
    {
        await cut.WaitForStateAsync(() => cut.FindAll(".key-secret-value").Count == 1, Timeouts.Render);
        return cut.Secret();
    }
}
