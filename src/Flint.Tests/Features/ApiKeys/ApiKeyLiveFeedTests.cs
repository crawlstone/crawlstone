using Flint.Features.ApiKeys;
using Flint.Infrastructure.Errors;
using Flint.Infrastructure.Live;
using Flint.Tests.Features.ApiKeys.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.ApiKeys;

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

    private ApiKeyAdministration FailingBeforeCommit()
    {
        var store = Host.Services.GetRequiredService<IDocumentStore>();
        var storage = ActivatorUtilities.CreateInstance<ApiKeyStorage>(
            Host.Services, FailingStore.Of(store, afterCommit: false));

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
    [InlineData("rename")]
    [InlineData("limit")]
    [InlineData("rotate")]
    [InlineData("revoke")]
    public async Task Given_A_Save_That_Fails_Nothing_Is_Told(string change)
    {
        // Arrange
        var issued = await IssueAsync();
        using var listener = Listen();

        // Act
        var act = () => ChangeAsync(FailingBeforeCommit(), change, issued.Id);

        // Assert
        await act.Should().ThrowAsync<IOException>();
        _updates.Should().Be(0);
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
        await act.Should().ThrowAsync<FlintException>();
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
