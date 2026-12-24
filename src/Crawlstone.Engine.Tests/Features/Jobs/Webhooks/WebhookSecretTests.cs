using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Tests.Features.Jobs.Support;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Features.Jobs.Webhooks;

public class WebhookSecretTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private RuntimeSettings Settings => Service<RuntimeSettings>();

    private WebhookSecret Secret => Service<WebhookSecret>();

    private string Current => Service<IOptionsMonitor<WebhooksOptions>>().CurrentValue.SigningSecret;

    [Fact]
    public void Given_A_First_Start_There_Is_A_Secret_That_Nobody_Can_Read()
    {
        // Act
        var state = Settings.Get(WebhookSecret.Path);

        // Assert
        Current.Should().HaveLength(64);
        state.IsSet.Should().BeTrue();
        state.Value.Should().BeNull();
    }

    [Fact]
    public async Task Given_Another_Start_The_Secret_Stays()
    {
        // Arrange
        var before = Current;

        // Act
        await Secret.StartAsync(Ct);

        // Assert
        Current.Should().Be(before);
    }

    [Fact]
    public async Task A_Rotation_Reveals_The_New_Secret_Which_Is_In_Force_At_Once()
    {
        // Arrange
        var before = Current;
        var version = Settings.Get(WebhookSecret.Path).Version;

        // Act
        var revealed = await Secret.RotateAsync(version, Member, Ct);
        var tooLate = await Secret.RotateAsync(version, Member, Ct);

        // Assert
        tooLate.Should().BeNull();
        revealed!.Value.Should().NotBe(before);
        Current.Should().Be(revealed.Value);
        Settings.Get(WebhookSecret.Path).Version.Should().Be(revealed.Version);
    }

    [Fact]
    public async Task Given_A_Change_Of_Another_Setting_A_Rotation_Still_Knows_Its_Own_Version()
    {
        // Arrange
        const string other = "Search:CooldownSeconds";
        var version = Settings.Get(WebhookSecret.Path).Version;
        await Settings.ChangeAsync(other, "301", Settings.Get(other).Version, Member, Ct);

        // Act
        var rotated = await Secret.RotateAsync(version, Member, Ct);
        await Settings.ResetAsync(other, Settings.Get(other).Version, Member, Ct);

        // Assert
        rotated!.Version.Should().Be(Settings.Get(WebhookSecret.Path).Version);
        rotated.Version.Should().BeGreaterThan(version + 1);
    }
}
