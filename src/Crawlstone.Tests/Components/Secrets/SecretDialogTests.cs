using Crawlstone.Tests.Components.Secrets.Support;
using Crawlstone.Tests.Testing.Conventions;
using Crawlstone.Ui.Overlays.Dialogs;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Tests.Components.Secrets;

public class SecretDialogTests : SecretTestBase
{
    [Fact]
    public void Given_A_Question_It_Shows_No_Secret()
    {
        // Act
        var cut = RenderDialog();

        // Assert
        cut.Find("h2").TextContent.Should().Be("Make a new secret?");
        cut.Find(".dialog-body").TextContent.Should().Contain("The old one stops.");
        cut.FindAll(".one-time-secret").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Dismissed_Question_The_Page_Is_Told()
    {
        // Arrange
        var cut = RenderDialog();

        // Act
        await CloseAsync(cut);

        // Assert
        Cancels.Should().Be(1);
    }

    [Fact]
    public async Task Given_The_Answer_The_Secret_Takes_The_Place_Of_The_Question()
    {
        // Act
        var cut = await RenderSecretAsync();

        // Assert
        cut.Find("h2").TextContent.Should().Be("New secret");
        cut.Find(".one-time-secret-value").TextContent.Should().Be(Secret);
        cut.Find(".dialog-body").TextContent.Should().NotContain("The old one stops.");
    }

    [Fact]
    public async Task The_Secret_Stands_In_One_Place_Of_The_Page()
    {
        // Act
        var cut = await RenderSecretAsync();

        // Assert
        cut.Markup.Split(Secret).Should().HaveCount(2);
    }

    [Fact]
    public async Task It_Carries_The_Mark_That_Keeps_A_Tab_Without_Its_Circuit_From_Reloading()
    {
        // Arrange
        var script = Path.Combine(TestSources.RepositoryDirectory, "src/Crawlstone/wwwroot/js/reconnect.js");

        // Act
        var cut = await RenderSecretAsync();
        var kept = await File.ReadAllTextAsync(script, Ct);

        // Assert
        cut.FindAll("dialog[data-state=open] [data-shown-once]").Should().ContainSingle();
        kept.Should().Contain("dialog[open] :is(input, textarea, [data-shown-once])");
    }

    [Fact]
    public async Task Its_Parts_Take_The_Names_The_Page_Gives_Them()
    {
        // Act
        var cut = await RenderSecretAsync();

        // Assert
        cut.FindAll(".sample.other .sample-value.other-value").Should().ContainSingle();
        cut.FindAll(".sample-status.other-status").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_New_Secret_The_Copy_Button_Takes_The_Focus()
    {
        // Arrange
        var cut = RenderDialog();
        var copy = "";
        cut.OnMarkupUpdated += (_, _) => copy = CreatedCopyButton(cut) ?? copy;

        // Act
        await cut.InvokeAsync(() => Keeper.MakeAsync(() => Task.FromResult<string?>(Secret)));

        // Assert
        JSInterop.FocusCalls.Should().ContainSingle();
        ((ElementReference)JSInterop.FocusCalls[0].Arguments[0]!).Id.Should().Be(copy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Browser_That_Closes_It_The_Secret_Opens_Again_With_The_Focus_On_Copy(bool isCopied)
    {
        // Arrange
        var cut = await RenderSecretAsync();
        if (isCopied) await ClickAsync(cut, "Copy");
        var focused = JSInterop.FocusCalls.Count;

        // Act
        await CloseAsync(cut);

        // Assert
        IsOpen(cut).Should().BeTrue();
        cut.Find(".one-time-secret-value").TextContent.Should().Be(Secret);
        JSInterop.FocusCalls.Should().HaveCount(focused + 1);
        Closes.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Secret_On_Its_Way_The_Dialog_Stays()
    {
        // Arrange
        var made = new TaskCompletionSource<string?>();
        var cut = RenderDialog();
        var making = cut.InvokeAsync(() => Keeper.MakeAsync(() => made.Task));
        var isDismissible = cut.FindComponent<Dialog>().Instance.Dismissible;

        // Act
        await CloseAsync(cut);
        var isHeld = IsOpen(cut);
        made.SetResult(Secret);
        await making;

        // Assert
        Cancels.Should().Be(0);
        isHeld.Should().BeTrue();
        isDismissible.Should().BeFalse();
        cut.Find(".one-time-secret-value").TextContent.Should().Be(Secret);
    }

    [Fact]
    public async Task Focus_Selects_The_Whole_Secret_And_A_Copy_Without_It_Goes_No_Further()
    {
        // Act
        var cut = await RenderSecretAsync();

        // Assert
        var value = cut.Find(".one-time-secret-value");
        value.GetAttribute("tabindex").Should().Be("0");
        value.GetAttribute("onfocus").Should().Be("getSelection().selectAllChildren(this)");
        value.GetAttribute("oncopy").Should().Contain("includes(this.textContent)) event.stopPropagation()");
    }

    [Fact]
    public async Task Given_No_Copy_It_Cannot_Be_Called_Stored_Even_By_A_Late_Click()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        var isDisabled = Button(cut, Stored).HasAttribute("disabled");

        // Act
        await ClickLateAsync(cut, Stored);

        // Assert
        isDisabled.Should().BeTrue();
        IsOpen(cut).Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Tried_Copy_It_Can_Be_Called_Stored(bool worked)
    {
        // Arrange
        GivenAClipboard(worked);
        var cut = await RenderSecretAsync();
        await ClickAsync(cut, "Copy");

        // Act
        await ClickAsync(cut, Stored);

        // Assert
        IsOpen(cut).Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Copy_By_Hand_It_Can_Be_Called_Stored()
    {
        // Arrange
        var cut = await RenderSecretAsync();

        // Act
        await cut.Find(".one-time-secret-value").TriggerEventAsync("oncopy", new ClipboardEventArgs());

        // Assert
        Button(cut, Stored).HasAttribute("disabled").Should().BeFalse();
        cut.Find("[role=status]").TextContent.Should().Be("Copied");
    }

    [Theory]
    [InlineData(null, false, "Copy the secret, then choose \"I have stored it\".")]
    [InlineData(true, false, "Copied")]
    [InlineData(false, false, "Copy failed. Select the secret and copy it instead.")]
    [InlineData(null, true, "Copy the secret, then choose \"I have stored it\".")]
    [InlineData(true, true, "Choose \"I have stored it\" to close this.")]
    [InlineData(false, true, "Select the secret and copy it, then choose \"I have stored it\".")]
    public async Task One_Line_Says_What_To_Do_Next(bool? copied, bool isHeld, string expected)
    {
        // Arrange
        if (copied is { } worked) GivenAClipboard(worked);
        var cut = await RenderSecretAsync();
        if (copied is not null) await ClickAsync(cut, "Copy");

        // Act
        if (isHeld) await DismissAsync(cut);

        // Assert
        cut.Find(".one-time-secret-status").TextContent.Trim().Should().Be(expected);
        cut.FindAll(".one-time-secret-held[role=alert]").Should().HaveCount(isHeld ? 1 : 0);
        IsOpen(cut).Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Note_That_Holds_The_Next_Copy_Takes_It_Away()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        await DismissAsync(cut);

        // Act
        await ClickAsync(cut, "Copy");

        // Assert
        cut.FindAll(".one-time-secret-held").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Secret_Somebody_Replaced_It_Says_So_And_Closes()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        Replace(cut);
        await ReadAsync(cut);
        var note = cut.Find(".other-replaced[role=alert]").TextContent.Trim();

        // Act
        await ClickAsync(cut, "Close");

        // Assert
        note.Should().Be("Ben Moser changed it meanwhile.");
        IsOpen(cut).Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Secret_Somebody_Replaced_Nothing_Asks_To_Store_It_Any_More()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        var before = cut.Find(".dialog-description").TextContent;

        // Act
        Replace(cut);

        // Assert
        before.Should().Be("It isn't shown again.");
        cut.Find(".dialog-description").TextContent
            .Should().Be("Somebody changed this secret meanwhile, so don't store it.");
    }

    [Fact]
    public async Task Given_A_Secret_Somebody_Replaced_Escape_Closes_It()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        Replace(cut);
        await ReadAsync(cut);

        // Act
        await CloseAsync(cut);

        // Assert
        Closes.Should().Be(1);
        IsOpen(cut).Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Click_From_Before_The_News_Showed_The_Replaced_Secret_Stays()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        await ClickAsync(cut, "Copy");
        JSInterop.SetupVoid("Date.now");
        Replace(cut);

        // Act
        await ClickAsync(cut, "Close");

        // Assert
        IsOpen(cut).Should().BeTrue();
        Button(cut, "Close").GetAttribute("aria-busy").Should().Be("true");
        cut.Find(".other-replaced").TextContent.Should().Contain("Ben Moser changed it meanwhile.");
    }

    [Fact]
    public async Task Given_A_Page_That_Still_Tells_Of_The_Last_One_A_New_Secret_Is_Not_Called_Replaced()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        Replace(cut);
        await ReadAsync(cut);
        await ClickAsync(cut, "Close");
        await CloseAsync(cut);

        // Act
        await cut.InvokeAsync(() => Keeper.MakeAsync(() => Task.FromResult<string?>(Secret)));

        // Assert
        cut.FindAll(".other-replaced").Should().BeEmpty();
        Button(cut, Stored).HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_Answer_That_Got_Lost_The_Browser_Is_Asked_Again_After_A_While()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        JSInterop.SetupVoid("Date.now").SetException(new TaskCanceledException());
        Replace(cut);
        JSInterop.SetupVoid("Date.now").SetVoidResult();
        await ReadAsync(cut);
        var isHeld = Keeper.MustStay;

        // Act
        await ReadAsync(cut);
        await ClickAsync(cut, "Close");

        // Assert
        isHeld.Should().BeTrue();
        IsOpen(cut).Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Stored_Secret_The_Closed_Dialog_Lets_Go_Of_It_And_Tells_The_Page()
    {
        // Arrange
        var cut = await RenderSecretAsync();
        await ClickAsync(cut, "Copy");
        await ClickAsync(cut, Stored);

        // Act
        await CloseAsync(cut);

        // Assert
        Closes.Should().Be(1);
        Keeper.Secret.Should().BeNull();
        cut.Markup.Should().NotContain(Secret);
    }

    [Fact]
    public async Task Given_A_Dialog_That_Is_Closing_The_Question_Does_Not_Come_Back()
    {
        // Arrange
        var titles = new List<string>();
        var cut = await RenderSecretAsync();
        await ClickAsync(cut, "Copy");
        cut.OnMarkupUpdated += (_, _) => titles.AddRange(cut.FindAll("h2").Select(title => title.TextContent));

        // Act
        await ClickAsync(cut, Stored);

        // Assert
        titles.Should().NotContain("Make a new secret?");
    }

    private static Task DismissAsync(IRenderedComponent<Crawlstone.Components.Secrets.SecretDialog> cut) =>
        cut.InvokeAsync(() => cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty));

    private void GivenAClipboard(bool works)
    {
        var clipboard = JSInterop.SetupModule("./_content/Crawlstone.Ui/js/clipboard.js");
        clipboard.Setup<bool>("writeText", _ => true).SetResult(works);
    }

    // Only the render that creates the button holds its reference id
    private static string? CreatedCopyButton(IRenderedComponent<Crawlstone.Components.Secrets.SecretDialog> cut) =>
        cut.FindAll(".one-time-secret button").FirstOrDefault()?.ReferenceId is { Length: > 0 } id
            ? id
            : null;
}
