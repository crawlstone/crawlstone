using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Tests.Features.ApiKeys.Pages.Support;
using Crawlstone.Tests.Features.ApiKeys.Support;

namespace Crawlstone.Tests.Features.ApiKeys.Pages;

public class RotateKeyDialogTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Fact]
    public async Task Names_When_The_Old_Key_Stops()
    {
        // Arrange
        await IssueAsync();
        var cut = await RenderListAsync();

        // Act
        await cut.ChooseAsync("Rotate key");

        // Assert
        cut.Dialog().Should().Contain("The old key works until 3 Nov 2026, 08:00.");
    }

    [Fact]
    public async Task Rotates_The_Key_And_Shows_The_New_Secret_Once()
    {
        // Arrange
        var issued = await IssueAsync();
        var cut = await RenderListAsync();
        await cut.ChooseAsync("Rotate key");

        // Act
        await cut.SubmitAsync();
        await cut.WaitForStateAsync(() => cut.FindAll(".key-secret-value").Count == 1, Timeouts.Render);
        var secret = cut.Find(".key-secret-value").TextContent.Trim();
        var stored = await StoredAsync(issued.Id);
        await cut.ClickAsync("Copy");
        await cut.ClickAsync("I have stored it");
        await cut.CloseDialogAsync();

        // Assert
        stored.Hash.Should().Be(ApiKeySecret.Parse(secret)!.Hash);
        stored.PreviousHash.Should().Be(issued.Secret.Hash);
        cut.Markup.Should().NotContain(secret);
    }

    [Fact]
    public async Task Given_A_Key_From_An_Earlier_Rotation_It_Says_That_One_Stops_At_Once()
    {
        // Arrange
        var issued = await IssueAsync();
        await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);
        var cut = await RenderListAsync();

        // Act
        await cut.ChooseAsync("Rotate key");

        // Assert
        cut.Dialog().Should().Contain("The key from the last rotation stops at once.");
    }
}
