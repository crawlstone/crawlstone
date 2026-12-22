using Flint.Tests.Features.ApiKeys.Pages.Support;

namespace Flint.Tests.Features.ApiKeys.Pages;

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
