using Flint.Components.Ui.Overlays;
using Flint.Features.ApiKeys;
using Flint.Tests.Features.ApiKeys.Pages.Support;

namespace Flint.Tests.Features.ApiKeys.Pages;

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

    private async Task<IRenderedComponent<Flint.Features.ApiKeys.Pages.ApiKeysPage>> OpenAsync(bool withKeys = false)
    {
        var cut = withKeys
            ? await RenderListAsync()
            : await RenderEmptyAsync();

        await cut.ClickAsync("Issue key");
        return cut;
    }

    private async Task<string> IssueInTheDialogAsync(IRenderedComponent<Flint.Features.ApiKeys.Pages.ApiKeysPage> cut)
    {
        await cut.TypeAsync(0, Key.Name);
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => cut.FindAll(".key-secret-value").Count == 1, Timeouts.Render);

        return cut.Find(".key-secret-value").TextContent.Trim();
    }
}
