using Flint.Features.ApiKeys;
using Flint.Tests.Features.ApiKeys.Support;

namespace Flint.Tests.Features.ApiKeys;

public class RevokeApiKeyTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Key_In_Use_On_Two_Instances_Both_Refuse_The_Next_Request()
    {
        // Arrange
        var issued = await IssueAsync();
        var before = await StatusOfAsync(Other, issued.Secret);

        // Act
        await Keys.RevokeAsync(issued.Id, Member, Ct);
        var here = await StatusOfAsync(Host, issued.Secret);
        var there = await StatusOfAsync(Other, issued.Secret);

        // Assert
        before.Should().Be(200);
        here.Should().Be(401);
        there.Should().Be(401);
    }

    [Fact]
    public async Task Given_A_Rotation_Under_Way_Both_Secrets_Stop()
    {
        // Arrange
        var issued = await IssueAsync();
        var rotated = await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);

        // Act
        await Keys.RevokeAsync(issued.Id, Member, Ct);
        var previous = await StatusOfAsync(issued.Secret);
        var current = await StatusOfAsync(rotated.Secret);

        // Assert
        previous.Should().Be(401);
        current.Should().Be(401);
    }

    [Fact]
    public async Task Given_A_Revoked_Key_Revoking_It_Again_Changes_Nothing()
    {
        // Arrange
        var issued = await IssueAsync();
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        await Keys.RevokeAsync(issued.Id, Member, Ct);
        var stream = await FetchStreamAsync(issued.Id);

        // Assert
        stream.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_A_Rotation_At_The_Same_Moment_No_Secret_Works_Afterwards()
    {
        // Arrange
        var issued = await IssueAsync();
        IssuedApiKey? rotated = null;

        // Act
        await Task.WhenAll(
            Keys.RevokeAsync(issued.Id, Member, Ct),
            Record.ExceptionAsync(RotateAsync).AsTask());
        var old = await StatusOfAsync(issued.Secret);
        var current = rotated is null ? 401 : await StatusOfAsync(rotated.Secret);

        // Assert
        old.Should().Be(401);
        current.Should().Be(401);

        async Task RotateAsync() =>
            rotated = await OtherKeys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);
    }

    [Fact]
    public async Task Given_A_Revoked_Key_It_Says_When_It_Was_Revoked()
    {
        // Arrange
        var issued = await IssueAsync();
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        var key = await LoadAsync<ApiKey>(issued.Id);
        var stream = await FetchStreamAsync(issued.Id);

        // Assert
        key!.RevokedAt.Should().BeCloseTo(stream[1].Timestamp, TimeSpan.FromSeconds(1));
    }
}
