using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Tests.Components.ApiKeys.Support;
using Crawlstone.Tests.Testing.Design.Overlays;
using Crawlstone.Ui.Forms.Filters;
using Marten;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Crawlstone.Tests.Components.ApiKeys;

public class ApiKeysPageTests(ApiKeysPageFixture fixture) : ApiKeysPageTestBase(fixture)
{
    [Fact]
    public async Task Given_No_Keys_It_Offers_To_Issue_The_First()
    {
        // Act
        var cut = await RenderEmptyAsync();

        // Assert
        cut.Markup.Should().Contain("No API keys yet.");
        cut.Markup.Should().Contain("Issue the first key");
    }

    [Fact]
    public async Task Shows_A_Key_By_Its_Ending_As_Never_Used_At_The_Default_Limit()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var cut = await RenderListAsync();

        // Assert
        cut.Table().Should().Contain(Key.Name.Default);
        cut.Table().Should().Contain($"crawlstone_…{issued.Secret.LastFour}");
        cut.Table().Should().Contain("Never used");
        cut.Table().Should().Contain("300 (default)");
        cut.Markup.Should().NotContain(issued.Secret.Reveal());
    }

    [Fact]
    public async Task Given_A_Revoked_Key_It_Offers_No_Actions()
    {
        // Arrange
        var issued = await IssueAsync();
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        var cut = await RenderListAsync();

        // Assert
        cut.Table().Should().Contain("Revoked");
        cut.FindAll("td.key-actions button").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Rotation_The_Row_Says_The_Old_Key_Still_Works()
    {
        // Arrange
        var issued = await IssueAsync();
        await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);

        // Act
        var cut = await RenderListAsync();

        // Assert
        cut.Table().Should().Contain("Old key stops in 1 d");
    }

    [Fact]
    public async Task Given_A_List_Still_Loading_It_Shows_Skeletons()
    {
        // Arrange
        await using var connection = Store.Storage.Database.CreateConnection();
        await connection.OpenAsync(Ct);
        await using var transaction = await connection.BeginTransactionAsync(Ct);
        await using var command = new NpgsqlCommand(
            "lock table public.mt_doc_apikey in access exclusive mode", (NpgsqlConnection)connection, transaction);

        await command.ExecuteNonQueryAsync(Ct);

        // Act
        var cut = RenderPage();
        var loading = cut.FindAll("[aria-busy=true] .skeleton").Count;
        await transaction.RollbackAsync(Ct);
        await cut.WaitForStateAsync(() => cut.Markup.Contains("No API keys yet."), Timeouts.Render);

        // Assert
        loading.Should().BePositive();
    }

    [Fact]
    public async Task Shows_How_To_Call_Crawlstone_At_This_Address()
    {
        // Act
        var cut = await RenderEmptyAsync();

        // Assert
        var address = Services.GetRequiredService<NavigationManager>().BaseUri;
        var code = cut.FindAll(".call-crawlstone pre").Select(block => block.TextContent).ToList();
        code[0].Should().Contain($"{address}api/v1/scrape");
        code[1].Should().Contain("new FirecrawlClient(");
    }

    [Fact]
    public async Task Given_A_Change_Elsewhere_The_List_Shows_It()
    {
        // Arrange
        var cut = await RenderEmptyAsync();
        await IssueAsync();

        // Act
        Feed.Publish(new LiveUpdate("api-keys"));
        Fixture.Clock.Advance(TimeSpan.FromMilliseconds(200));

        // Assert
        await cut.WaitForStateAsync(() => cut.Markup.Contains(Key.Name.Default), Timeouts.Render);
    }

    [Fact]
    public async Task Given_A_Key_Issued_By_Another_Caller_The_List_Shows_It()
    {
        // Arrange
        var cut = await RenderEmptyAsync();

        // Act
        await IssueAsync();
        Fixture.Clock.Advance(TimeSpan.FromMilliseconds(200));

        // Assert
        await cut.WaitForStateAsync(() => cut.Markup.Contains(Key.Name.Default), Timeouts.Render);
    }

    [Fact]
    public async Task Given_An_Address_Asking_To_Issue_It_Opens_The_Dialog_And_Drops_The_Question()
    {
        // Arrange
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/api-keys?action=issue");

        // Act
        var cut = await RenderEmptyAsync();

        // Assert
        await cut.WaitForStateAsync(() => cut.FindAll("#issue-key").Count == 1, Timeouts.Render);
        navigation.Uri.Should().EndWith("/api-keys");
    }

    [Fact]
    public async Task Given_Somebody_Who_Has_Gone_On_Dropping_The_Question_Does_Not_Lead_Back()
    {
        // Arrange
        JSInterop.SetupModule(FilterAddress.ModulePath).Setup<bool?>("go", _ => true).SetResult(false);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/api-keys?action=issue");

        // Act
        var cut = await RenderEmptyAsync();

        // Assert
        await cut.WaitForStateAsync(() => cut.FindAll("#issue-key").Count == 1, Timeouts.Render);
        navigation.Uri.Should().EndWith("/api-keys?action=issue");
    }

    [Fact]
    public async Task Given_The_Page_Open_Asking_To_Issue_Opens_The_Dialog_Too()
    {
        // Arrange
        var cut = await RenderEmptyAsync();

        // Act
        Services.GetRequiredService<NavigationManager>().NavigateTo("/api-keys?action=issue");

        // Assert
        await cut.WaitForStateAsync(() => cut.FindAll("#issue-key").Count == 1, Timeouts.Render);
    }

    [Fact]
    public async Task Given_Another_Try_That_Helps_Focus_Goes_To_The_Header_Button()
    {
        // Arrange
        await IssueAsync();
        await using var hidden = await HiddenKeyTable.HideAsync(Store);
        var cut = RenderPage();
        var header = cut.HeaderButtonReference();
        await cut.WaitForStateAsync(() => cut.FindAll(".empty-state").Count > 0, Timeouts.Render);
        await hidden.ShowAsync();

        // Act
        await cut.ClickAsync("Try again");
        await cut.WaitForStateAsync(() => cut.FindAll("tbody tr").Count > 0, Timeouts.Render);

        // Assert
        await cut.WaitForAssertionAsync(() => JSInterop.Assert.LastFocusOn(header), Timeouts.Render);
    }
}
