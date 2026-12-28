using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.ApiKeys;

public class ApiKeyLiveFeedTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    private int _updates;

    private IDisposable Listen(Action? onUpdate = null) =>
        Host.Services.GetRequiredService<ILiveFeed>().Subscribe(ApiKeyAdministration.LiveTopic, _ =>
        {
            _updates++;
            onUpdate?.Invoke();
            return Task.CompletedTask;
        });

    private ApiKeyAdministration Failing(bool afterCommit)
    {
        var store = Host.Services.GetRequiredService<IDocumentStore>();
        var storage = ActivatorUtilities.CreateInstance<ApiKeyStorage>(
            Host.Services, FailingStore.Of(store, afterCommit));

        return ActivatorUtilities.CreateInstance<ApiKeyAdministration>(Host.Services, storage);
    }

    [Theory]
    [InlineData("issue")]
    [InlineData("rename")]
    [InlineData("limit")]
    [InlineData("rotate")]
    [InlineData("revoke")]
    public async Task Every_Change_Is_Told_Once(string change)
    {
        // Arrange
        var issued = await IssueAsync();
        using var listener = Listen();

        // Act
        await ChangeAsync(Keys, change, issued.Id);

        // Assert
        _updates.Should().Be(1);
    }

    [Theory]
    [InlineData("issue")]
    [InlineData("rotate")]
    public async Task Given_A_New_Secret_That_Was_Not_Saved_Nothing_Is_Told(string change)
    {
        // Arrange
        var issued = await IssueAsync();
        using var listener = Listen();

        // Act
        var act = () => ChangeAsync(Failing(afterCommit: false), change, issued.Id);

        // Assert
        await act.Should().ThrowAsync<IOException>();
        _updates.Should().Be(0);
    }

    [Theory]
    [InlineData("rename")]
    [InlineData("limit")]
    [InlineData("revoke")]
    public async Task Given_A_Failure_After_The_Change_Was_Saved_It_Fails_And_Is_Told(string change)
    {
        // Arrange
        var issued = await IssueAsync();
        using var listener = Listen();

        // Act
        var act = () => ChangeAsync(Failing(afterCommit: true), change, issued.Id);

        // Assert
        await act.Should().ThrowAsync<IOException>();
        _updates.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Refused_Change_Nothing_Is_Told()
    {
        // Arrange
        await IssueAsync();
        var request = IssueApiKey();
        await IssueAsync(request with { Name = Key.Name.Updated });
        using var listener = Listen();

        // Act
        var act = () => IssueAsync(request);

        // Assert
        await act.Should().ThrowAsync<CrawlstoneException>();
        _updates.Should().Be(0);
    }

    [Fact]
    public async Task Is_Told_Only_Once_The_Change_Can_Be_Read()
    {
        // Arrange
        var store = Host.Services.GetRequiredService<IDocumentStore>();
        var found = false;
        using var listener = Listen(() => found = Task.Run(() => HasKeyAsync(store, Key.Name)).GetAwaiter().GetResult());

        // Act
        await IssueAsync();

        // Assert
        found.Should().BeTrue();
    }

    private static async Task<bool> HasKeyAsync(IDocumentStore store, string name)
    {
        await using var session = store.QuerySession();

        return await session.Query<ApiKey>().AnyAsync(key => key.Name == name, Ct);
    }

    private Task ChangeAsync(ApiKeyAdministration keys, string change, Guid id) =>
        change switch
        {
            "issue" => keys.IssueAsync(new IssueApiKey(Key.Name.Updated), Member, Ct),
            "rename" => keys.RenameAsync(id, Key.Name.Updated, Member, Ct),
            "limit" => keys.ChangeLimitAsync(id, Key.Limit, Member, Ct),
            "rotate" => keys.RotateAsync(id, TimeSpan.Zero, Member, Ct),
            _ => keys.RevokeAsync(id, Member, Ct)
        };
}
