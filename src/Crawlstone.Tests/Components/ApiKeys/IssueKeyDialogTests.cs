using Crawlstone.Components.ApiKeys;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Tests.Components.ApiKeys.Support;
using Crawlstone.Tests.Testing.Design.Overlays;
using Crawlstone.Ui.Overlays.Dialogs;

namespace Crawlstone.Tests.Components.ApiKeys;

public class IssueKeyDialogTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Fact]
    public async Task Issues_A_Key_With_Its_Name_And_Limit()
    {
        // Arrange
        var cut = await OpenAsync();
        await cut.TypeAsync(0, Key.Name);
        await cut.TypeAsync(1, $"{Key.Limit.Default}");

        // Act
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => cut.FindAll(".key-secret-value").Count == 1, Timeouts.Render);
        var keys = await Keys.ListAsync(Ct);

        // Assert
        keys.Should().ContainSingle();
        keys[0].Key.Name.Should().Be(Key.Name.Default);
        keys[0].Key.RequestsPerMinute.Should().Be(Key.Limit.Default);
        keys[0].Key.CreatedBy.Should().Be(Key.Member.Default);
    }

    [Fact]
    public async Task Shows_The_Secret_Until_It_Was_Stored_And_Never_Again()
    {
        // Arrange
        var cut = await OpenAsync();
        var secret = await IssueInTheDialogAsync(cut);

        // Act
        await cut.ClickAsync("Copy");
        await cut.ClickAsync("I have stored it");
        await cut.CloseDialogAsync();

        // Assert
        secret.Should().StartWith(ApiKeySecret.Prefix);
        cut.Markup.Should().NotContain(secret);
        cut.FindAll("dialog").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_The_Secret_Showing_A_Dismissal_Asks_For_The_Copy_Instead_Of_Closing()
    {
        // Arrange
        var cut = await OpenAsync();
        var secret = await IssueInTheDialogAsync(cut);

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<Dialog>().Instance.OnDismiss.InvokeAsync());

        // Assert
        cut.Dialog().Should().Contain("Copy the key, then choose");
        cut.Markup.Should().Contain(secret);
    }

    [Fact]
    public async Task Given_The_First_Key_Was_Stored_Focus_Goes_To_The_Header_Button()
    {
        // Arrange
        var cut = RenderPage();
        var header = cut.HeaderButtonReference();
        await cut.WaitForStateAsync(() => cut.FindAll(".empty-state").Count > 0, Timeouts.Render);
        await cut.ClickAsync("Issue key");
        await IssueInTheDialogAsync(cut);

        // Act
        await cut.ClickAsync("Copy");
        await cut.ClickAsync("I have stored it");
        await cut.CloseDialogAsync();

        // Assert
        JSInterop.Assert.LastFocusOn(header);
    }

    [Fact]
    public async Task Given_A_Copied_Key_A_Dismissal_No_Longer_Asks_For_The_Copy()
    {
        // Arrange
        JSInterop.Mode = JSRuntimeMode.Loose;
        var clipboard = JSInterop.SetupModule("./_content/Crawlstone.Ui/js/clipboard.js");
        clipboard.Setup<bool>("writeText", _ => true).SetResult(true);
        var cut = await OpenAsync();
        await IssueInTheDialogAsync(cut);
        await cut.ClickAsync("Copy");

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<Dialog>().Instance.OnDismiss.InvokeAsync());

        // Assert
        cut.Dialog().Should().Contain("Choose \"I have stored it\" to close this.");
        cut.Dialog().Should().NotContain("Copy the key, then choose");
    }

    [Theory]
    [InlineData("many")]
    [InlineData("0")]
    [InlineData("1,5")]
    [InlineData("1.5")]
    [InlineData("10,00")]
    public async Task Given_A_Refused_Limit_Focus_Goes_To_The_Limit_Field(string limit)
    {
        // Arrange
        var cut = await OpenAsync();
        await cut.TypeAsync(0, Key.Name);
        await cut.TypeAsync(1, limit);

        // Act
        await cut.SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => JSInterop.VerifyInvoke("focusInvalid"), Timeouts.Render);
        cut.InvalidFields().Should().Equal("Requests per minute");
    }

    [Fact]
    public async Task Given_A_Browser_That_Closes_It_Anyway_The_Secret_Stays()
    {
        // Arrange
        var cut = await OpenAsync();
        var secret = await IssueInTheDialogAsync(cut);

        // Act
        await cut.CloseDialogAsync();

        // Assert
        cut.Markup.Should().Contain(secret);
    }

    [Fact]
    public async Task Given_A_Name_Another_Key_Has_The_Name_Field_Says_So()
    {
        // Arrange
        await IssueAsync();
        var cut = await OpenAsync(withKeys: true);
        await cut.TypeAsync(0, Key.Name);

        // Act
        await cut.SubmitAsync();

        // Assert
        await cut.WaitForStateAsync(() => cut.Dialog().Contains("Another key has this name"), Timeouts.Render);
    }

    [Fact]
    public async Task Given_A_Name_Another_Key_Has_Focus_Goes_To_The_Name_Field()
    {
        // Arrange
        await IssueAsync();
        var cut = await OpenAsync(withKeys: true);
        await cut.TypeAsync(0, Key.Name);

        // Act
        await cut.SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => JSInterop.VerifyInvoke("focusInvalid"), Timeouts.Render);
        cut.InvalidFields().Should().Equal("Name");
    }

    [Fact]
    public async Task Given_A_Limit_That_Is_No_Number_Nothing_Is_Issued()
    {
        // Arrange
        var cut = await OpenAsync();
        await cut.TypeAsync(0, Key.Name);
        await cut.TypeAsync(1, "many");

        // Act
        await cut.SubmitAsync();
        var keys = await Keys.ListAsync(Ct);

        // Assert
        cut.Dialog().Should().Contain("Enter a whole number, or leave it empty.");
        keys.Should().BeEmpty();
    }

    private async Task<IRenderedComponent<Crawlstone.Components.ApiKeys.ApiKeysPage>> OpenAsync(
        bool withKeys = false)
    {
        var cut = withKeys
            ? await RenderListAsync()
            : await RenderEmptyAsync();

        await cut.ClickAsync("Issue key");
        return cut;
    }

    private async Task<string> IssueInTheDialogAsync(
        IRenderedComponent<Crawlstone.Components.ApiKeys.ApiKeysPage> cut)
    {
        await cut.TypeAsync(0, Key.Name);
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => cut.FindAll(".key-secret-value").Count == 1, Timeouts.Render);

        return cut.Find(".key-secret-value").TextContent.Trim();
    }
}
