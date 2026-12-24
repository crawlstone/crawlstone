using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Proxies.Support;
using Crawlstone.Engine.Tests.Security.Secrets.Support;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Crawlstone.Engine.Tests.Features.ApiKeys;

public class ApiKeySecrecyTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    private NpgsqlDataSource Database => Host.Services.GetRequiredService<NpgsqlDataSource>();

    [Fact]
    public async Task Given_A_Planted_Secret_Every_Look_Finds_It()
    {
        // Arrange
        using var spans = new SpanRecorder();
        var issued = await IssueAsync();
        var secret = issued.Secret.Reveal();

        // Act
        var traced = Planted.PlantInSpan(secret);
        var logged = Host.Services.PlantInLog(secret);
        var rows = await Host.Services.PlantInTableAsync(secret, Ct);
        var found = await DatabaseText.WithAsync(Database, [secret], Ct);

        // Assert
        found.Should().HaveCount(rows);
        Logs.Text.Should().ContainAll(logged);
        spans.Text.Should().ContainAll(traced);
    }

    [Fact]
    public async Task Given_A_Key_Issued_Used_Rotated_And_Refused_No_Log_Line_Holds_It()
    {
        // Act
        var secrets = await UseAsync();

        // Assert
        Logs.Text.Should().Contain("Issued the API key");
        Logs.Text.Should().NotContainAny(secrets);
    }

    [Fact]
    public async Task Given_A_Key_Issued_Used_Rotated_And_Refused_No_Span_Holds_It()
    {
        // Arrange
        using var spans = new SpanRecorder();

        // Act
        var secrets = await UseAsync();

        // Assert
        spans.Text.Should().Contain(CallerEndpoints.Api);
        spans.Text.Should().NotContainAny(secrets);
    }

    [Fact]
    public async Task Given_A_Key_Issued_Used_Rotated_And_Refused_No_Table_Holds_It()
    {
        // Act
        var secrets = await UseAsync();

        // Assert
        var rows = await DatabaseText.WithAsync(Database, secrets, Ct);
        rows.Should().BeEmpty();
    }

    private async Task<string[]> UseAsync()
    {
        var issued = await IssueAsync();
        await StatusOfAsync(issued.Secret);
        var rotated = await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        await StatusOfAsync(issued.Secret);
        await StatusOfAsync(rotated.Secret);

        return [issued.Secret.Reveal(), rotated.Secret.Reveal()];
    }
}
