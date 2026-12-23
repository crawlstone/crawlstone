using Crawlstone.Tests.Features.ApiKeys.Pages.Support;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

public class KeyLimitDialogTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Fact]
    public async Task Given_An_Emptied_Field_The_Key_Takes_The_Default()
    {
        // Arrange
        var issued = await IssueAsync(Key.Limit);
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Change limit");
        await cut.TypeAsync(0, "");

        // Act
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => cut.Table().Contains("(default)"), Timeouts.Render);
        var stored = await StoredAsync(issued.Id);

        // Assert
        stored.RequestsPerMinute.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Limit_Written_As_The_List_Writes_It_The_Key_Takes_It()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Change limit");
        await cut.TypeAsync(0, 1_000.ToString("N0"));

        // Act
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => !cut.Table().Contains("(default)"), Timeouts.Render);
        var stored = await StoredAsync(issued.Id);

        // Assert
        stored.RequestsPerMinute.Should().Be(1_000);
    }

    [Fact]
    public async Task Given_A_Limit_Out_Of_Range_The_Field_Says_So()
    {
        // Arrange
        await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Change limit");
        await cut.TypeAsync(0, $"{Key.Limit.Invalid}");

        // Act
        await cut.SubmitAsync();

        // Assert
        await cut.WaitForStateAsync(() => cut.Dialog().Contains("must be between 1 and"), Timeouts.Render);
    }
}
