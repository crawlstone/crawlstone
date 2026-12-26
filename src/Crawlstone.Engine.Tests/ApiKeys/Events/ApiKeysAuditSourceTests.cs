using Crawlstone.Engine.ApiKeys.Events;
using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Engine.Audit.Log;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.ApiKeys.Events;

public class ApiKeysAuditSourceTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    private AuditLog Log => Host.Services.GetRequiredService<AuditLog>();

    [Fact]
    public async Task Given_A_Keys_Whole_Life_Every_Change_Is_An_Entry_Of_Its_Member()
    {
        // Arrange
        var issued = await IssueAsync();
        MomentPasses();
        await Keys.ChangeLimitAsync(issued.Id, Key.Limit, Member, Ct);
        MomentPasses();
        await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        MomentPasses();
        await Keys.RenameAsync(issued.Id, Key.Name.Updated, Member, Ct);
        MomentPasses();
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        var entries = await MineAsync();

        // Assert
        entries.Should().OnlyContain(entry => entry.Area == "API keys");
        entries
            .Select(entry => entry.Action)
            .Should().Equal(
                $"revoked the key {Key.Name.Updated}",
                $"renamed the key {Key.Name.Default}",
                $"rotated the key {Key.Name.Default}",
                $"changed the limit of the key {Key.Name.Default}",
                $"issued the key {Key.Name.Default}");
    }

    [Fact]
    public async Task Given_An_Issued_Key_The_Entry_Says_What_It_May_Do()
    {
        // Arrange
        var end = new DateTimeOffset(2031, 5, 4, 10, 30, 0, TimeSpan.FromHours(2));
        await IssueAsync(IssueApiKey() with { RequestsPerMinute = Key.Limit, ExpiresAt = end });

        // Act
        var entries = await MineAsync();

        // Assert
        entries[0].Changes.Should().Equal(
            new AuditChange("Limit", null, $"{Key.Limit.Default} per minute"),
            new AuditChange("Expires", null, "2031-05-04 08:30 UTC"));
    }

    [Fact]
    public async Task Given_A_Changed_Limit_The_Entry_Says_From_What_To_What()
    {
        // Arrange
        var issued = await IssueAsync();
        MomentPasses();
        await Keys.ChangeLimitAsync(issued.Id, Key.Limit, Member, Ct);

        // Act
        var entries = await MineAsync();

        // Assert
        entries[0].Changes.Should().Equal(new AuditChange("Limit", "Default", $"{Key.Limit.Default} per minute"));
    }

    // As a rebuild of the audit log reads an old event, when the key has moved on
    [Fact]
    public async Task Given_A_Key_Renamed_After_A_Rotation_The_Rotation_Names_It_As_It_Was()
    {
        // Arrange
        var issued = await IssueAsync();
        MomentPasses();
        await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        MomentPasses();
        await Keys.RenameAsync(issued.Id, Key.Name.Updated, Member, Ct);
        var stream = await FetchStreamAsync(issued.Id);
        await using var session = NewSession();

        // Act
        var note = await new ApiKeysAuditSource().DescribeAsync(stream[1], session, Ct);

        // Assert
        note.Action.Should().Be($"rotated the key {Key.Name.Default}");
    }

    private Task<IReadOnlyList<AuditEntry>> MineAsync()
    {
        var filter = new AuditFilter
        {
            Actor = Member.Name
        };

        return Log.ListAsync(filter, after: null, count: 10, Ct);
    }
}
