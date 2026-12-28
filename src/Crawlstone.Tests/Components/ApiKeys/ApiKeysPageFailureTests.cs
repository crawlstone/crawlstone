using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Tests.Components.ApiKeys.Support;
using Crawlstone.Tests.Testing.Design.Overlays;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Tests.Components.ApiKeys;

// A page whose database is away, so its own base class hands it keys nobody can read
public sealed class ApiKeysPageFailureTests : ApiKeysPageTestBase
{
    private readonly DocumentStore _away = DocumentStore.For(
        "Host=127.0.0.1;Port=1;Database=away;Username=crawlstone;Password=crawlstone;Timeout=2");

    public ApiKeysPageFailureTests(ApiKeysPageFixture fixture) : base(fixture)
    {
        var storage = new ApiKeyStorage(_away, NullLogger<ApiKeyStorage>.Instance);
        var unread = new ApiKeyAdministration(
            storage,
            new Ids(fixture.Clock),
            fixture.Clock,
            Feed,
            new IssueApiKeyValidator(),
            new RotateApiKeyValidator(),
            NullLogger<ApiKeyAdministration>.Instance);

        // The last registration wins
        Services.AddSingleton(unread);
    }

    [Fact]
    public async Task Given_Keys_That_Cannot_Be_Read_It_Says_So_And_Offers_To_Try_Again()
    {
        // Act
        var cut = RenderPage();
        await cut.WaitForStateAsync(() => cut.FindAll(".empty-state").Count > 0, Timeouts.Render);

        // Assert
        cut.Markup.Should().Contain("The keys couldn't be read.");
        cut.Markup.Should().Contain("Try again");
    }

    [Fact]
    public async Task Given_Another_Try_That_Fails_Focus_Goes_To_The_New_Button()
    {
        // Arrange
        var cut = RenderPage();
        await cut.WaitForStateAsync(() => cut.FindAll(".empty-state").Count > 0, Timeouts.Render);

        // Act
        await cut.ClickAsync("Try again");
        await cut.WaitForStateAsync(() => cut.FindAll(".empty-state").Count > 0, Timeouts.Render);

        // Assert
        var again = cut.ButtonReference("Try again");
        await cut.WaitForAssertionAsync(() => JSInterop.Assert.LastFocusOn(again), Timeouts.Render);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _away.Dispose();

        base.Dispose(disposing);
    }
}
