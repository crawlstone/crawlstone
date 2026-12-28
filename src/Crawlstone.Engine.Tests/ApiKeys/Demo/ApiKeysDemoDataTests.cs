using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Demo;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.Infrastructure.DemoData;
using Crawlstone.Engine.Tests.ApiKeys.Demo.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.ApiKeys.Demo;

public class ApiKeysDemoDataTests(ApiKeysDemoFixture fixture) : TestBase(fixture), IClassFixture<ApiKeysDemoFixture>
{
    private ApiKeysDemoData Demo =>
        Host.Services
            .GetServices<IDemoData>()
            .OfType<ApiKeysDemoData>()
            .Single();

    private async Task<IReadOnlyDictionary<string, ApiKey>> KeysAsync()
    {
        var keys = await Host.Services.GetRequiredService<ApiKeyAdministration>().ListAsync(Ct);

        return keys.ToDictionary(overview => overview.Key.Name, overview => overview.Key);
    }

    [Fact]
    public async Task Has_A_Rotated_A_Revoked_And_An_Expired_Key()
    {
        // Act
        await Demo.SeedAsync(Ct);
        var keys = await KeysAsync();
        var now = Fixture.Clock.GetUtcNow();

        // Assert
        keys[ApiKeysDemoData.Rotated].PreviousExpiresAt.Should().BeAfter(now);
        keys[ApiKeysDemoData.Rotated].IsActiveAt(now).Should().BeTrue();

        keys[ApiKeysDemoData.Revoked].RevokedAt.Should().NotBeNull();

        keys[ApiKeysDemoData.Expired].ExpiresAt.Should().BeBefore(now);
        keys[ApiKeysDemoData.Expired].IsActiveAt(now).Should().BeFalse();
    }

    [Fact]
    public async Task Each_Key_Was_Issued_Before_What_Ended_It()
    {
        // Act
        await Demo.SeedAsync(Ct);
        var keys = await KeysAsync();
        var now = Fixture.Clock.GetUtcNow();

        // Assert
        var expired = keys[ApiKeysDemoData.Expired];
        expired.CreatedAt.Should().BeBefore(expired.ExpiresAt!.Value);

        var revoked = keys[ApiKeysDemoData.Revoked];
        revoked.CreatedAt.Should().BeOnOrBefore(revoked.RevokedAt!.Value);

        var rotated = keys[ApiKeysDemoData.Rotated];
        rotated.CreatedAt.Should().BeOnOrBefore(now);
        rotated.CreatedAt.Should().BeBefore(rotated.PreviousExpiresAt!.Value);
    }

    [Fact]
    public async Task Given_A_Second_Run_It_Changes_Nothing()
    {
        // Arrange
        await Demo.SeedAsync(Ct);
        var first = await KeysAsync();

        // Act
        await Demo.SeedAsync(Ct);
        var second = await KeysAsync();

        // Assert
        second.Should().BeEquivalentTo(first);
    }
}
