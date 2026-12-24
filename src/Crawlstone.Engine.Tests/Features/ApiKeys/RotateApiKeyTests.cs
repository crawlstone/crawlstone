using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.Features.ApiKeys;

public class RotateApiKeyTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Grace_Both_Secrets_Work_Until_It_Ends()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var rotated = await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);
        var during = await StatusOfAsync(issued.Secret);
        Fixture.Clock.Advance(ApiKeyAdministration.DefaultGrace);
        var after = await StatusOfAsync(issued.Secret);
        var current = await StatusOfAsync(rotated.Secret);

        // Assert
        during.Should().Be(200);
        after.Should().Be(401);
        current.Should().Be(200);
    }

    [Fact]
    public async Task Given_No_Grace_The_Old_Secret_Stops_At_Once()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        var status = await StatusOfAsync(Other, issued.Secret);

        // Assert
        status.Should().Be(401);
    }

    [Fact]
    public async Task Given_A_Second_Rotation_The_First_Secret_Stops_At_Once()
    {
        // Arrange
        var issued = await IssueAsync();
        var second = await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);

        // Act
        await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);
        var first = await StatusOfAsync(issued.Secret);
        var previous = await StatusOfAsync(second.Secret);

        // Assert
        first.Should().Be(401);
        previous.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Key_That_Ends_Within_The_Grace_The_Old_Secret_Ends_With_It()
    {
        // Arrange
        var end = Now.AddHours(1);
        var issued = await IssueAsync(IssueApiKey() with { ExpiresAt = end });

        // Act
        var rotated = await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);

        // Assert
        rotated.OldExpiresAt.Should().Be(end);
    }

    [Fact]
    public async Task Given_An_Expired_Key_It_Is_Refused()
    {
        // Arrange
        var issued = await IssueAsync(IssueApiKey() with { ExpiresAt = Now.AddHours(1) });
        Fixture.Clock.Advance(TimeSpan.FromHours(1));

        // Act
        var exception = await Record.ExceptionAsync(
            () => Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct));

        // Assert
        exception.Assert.Refused(ErrorCode.InvalidRequest);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(31)]
    public async Task Given_A_Grace_Out_Of_Range_It_Is_Refused(int days)
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var exception = await Record.ExceptionAsync(
            () => Keys.RotateAsync(issued.Id, TimeSpan.FromDays(days), Member, Ct));

        // Assert
        exception.Assert.RefusedField("grace");
    }
}
