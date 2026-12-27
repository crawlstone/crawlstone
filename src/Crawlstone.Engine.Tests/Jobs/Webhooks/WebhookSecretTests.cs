using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Tests.Jobs.Support;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Jobs.Webhooks;

public class WebhookSecretTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private WebhookSecret Secret => Service<WebhookSecret>();

    private string Current => Service<IOptionsMonitor<WebhooksOptions>>().CurrentValue.SigningSecret;

    [Fact]
    public async Task Given_A_First_Start_There_Is_A_Secret_That_Nobody_Can_Read()
    {
        // Act
        var state = await StateAsync();

        // Assert
        Current.Should().HaveLength(64);
        state.Settings.Should().ContainSingle();
        state.Settings[0].IsSet.Should().BeTrue();
        state.Settings[0].Value.Should().BeNull();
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
        var state = await StateAsync();

        // Act
        var revealed = await Secret.RotateAsync(state.Revision, Member, Ct);
        var tooLate = await Secret.RotateAsync(state.Revision, Member, Ct);

        // Assert
        var after = await StateAsync();
        tooLate.Should().BeNull();
        revealed!.Value.Should().NotBe(before);
        Current.Should().Be(revealed.Value);
        after.Revision.Should().Be(revealed.Revision);
    }

    [Fact]
    public async Task Given_A_Change_Of_Another_Section_A_Rotation_Still_Knows_Its_Own_Revision()
    {
        // Arrange
        var editor = Service<ISettingsEditor>();
        var model = editor.Sections.Single(section => section.Key == "Llm");
        var before = await StateAsync();
        var other = await editor.ReadAsync(model, Ct);
        var changed = await editor.SaveAsync(model, ModelNamed("other"), other.Revision, Member, Ct);

        // Act
        var rotated = await Secret.RotateAsync(before.Revision, Member, Ct);
        await editor.SaveAsync(model, ModelNamed(null), changed.Revision, Member, Ct);

        // Assert
        var after = await StateAsync();
        rotated!.Revision.Should().Be(after.Revision);
        rotated.Revision.Should().BeGreaterThan(before.Revision + 1);
    }

    [Fact]
    public async Task Given_Another_Webhook_Setting_Changed_A_Rotation_Is_No_Conflict()
    {
        // Arrange
        var editor = Service<ISettingsEditor>();
        var before = await StateAsync();
        var other = await editor.ReadAsync(WebhooksSections.Deliveries, Ct);
        var changed = await editor.SaveAsync(
            WebhooksSections.Deliveries, AllowHttp("false"), other.Revision, Member, Ct);

        var isRefused = !Service<IOptionsMonitor<WebhooksOptions>>().CurrentValue.AllowHttp;

        // Act
        var rotated = await Secret.RotateAsync(before.Revision, Member, Ct);
        await editor.SaveAsync(WebhooksSections.Deliveries, AllowHttp(null), changed.Revision, Member, Ct);

        // Assert
        isRefused.Should().BeTrue();
        rotated.Should().NotBeNull();
    }

    private static Dictionary<string, string?> AllowHttp(string? value) =>
        new()
        {
            [nameof(WebhooksOptions.AllowHttp)] = value
        };

    private static Dictionary<string, string?> ModelNamed(string? name) =>
        new()
        {
            ["Model"] = name
        };

    private Task<SectionState> StateAsync() => Service<ISettingsEditor>().ReadAsync(Secret.Section, Ct);
}
